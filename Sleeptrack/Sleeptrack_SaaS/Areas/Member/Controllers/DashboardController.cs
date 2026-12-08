using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member")]
[Authorize(Roles = AppRoles.User)]
public class DashboardController(AppDbContext db, ICurrentUser user, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("tableau-de-bord")]
    public IActionResult Index() => View();

    [HttpGet("tableau-de-bord/react")]
    public IActionResult Interactive(int? days) => RedirectToAction(nameof(Index), new { days });


    [HttpGet("api/dashboard")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = AppRoles.User)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> Data(int days = 7, CancellationToken ct = default) => DashboardDataAsync(days, ct);

    [HttpGet("tableau-de-bord/donnees")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> BrowserData(int days = 7, CancellationToken ct = default) => DashboardDataAsync(days, ct);

    private async Task<IActionResult> DashboardDataAsync(int days, CancellationToken ct)
    {
        var dashboard = await LoadDashboardAsync(days, ct);
        var metrics = dashboard.Metrics;
        var trends = dashboard.Trends;
        return Ok(new
        {
            dashboard.Metrics,
            dashboard.Trends,
            dashboard.RecentNights,
            dashboard.SleepInsight,
            Display = new
            {
                Duration = metrics.MinutesAsleep is int minutes
                    ? localizer["Dashboard.DurationValue", minutes / 60, minutes % 60].Value : null,
                Goal = localizer["Dashboard.GoalHours", metrics.TargetSleepHours].Value,
                ScoreDate = metrics.LatestDate is DateTime date
                    ? localizer["Dashboard.ScoreDate", date.ToString("d")].Value : null,
                Regularity = metrics.AverageRegularityMinutes is double deviation
                    ? localizer["Dashboard.RegularityValue", Math.Round(deviation)].Value : null,
                RegularityBreakdown = localizer["Dashboard.RegularityBreakdownValue",
                    FormatDeviation(metrics.BedtimeDeviationMinutes), FormatDeviation(metrics.WakeDeviationMinutes)].Value,
                Coverage = localizer["Phase4.Coverage", trends.AvailableDays, trends.Days].Value,
                Average = trends.AverageScore is decimal average ? localizer["Phase4.Average", average].Value : null,
                Comparison = trends.AverageScore is decimal current && trends.PreviousAverage is decimal previous
                    ? localizer["Phase4.Comparison", current - previous].Value : null
            }
        });
    }

    private static string FormatDeviation(double? value) =>
        value is double deviation ? Math.Round(deviation).ToString("0") : "—";

    private async Task<MemberDashboardViewModel> LoadDashboardAsync(int days, CancellationToken ct)
    {
        if (days is not (7 or 30 or 90)) days = 7;
        var userId = await user.GetUserIdAsync(ct);
        var profile = await db.Users.AsNoTracking()
            .Where(account => account.Id == userId)
            .Select(account => new { account.TargetSleepHours, account.Timezone })
            .SingleAsync(ct);
        var recentEntries = await db.SleepEntries.AsNoTracking()
            .Where(night => night.UserId == userId)
            .OrderByDescending(night => night.Date)
            .Take(3)
            .Select(night => night.Date)
            .ToListAsync(ct);
        var recentScores = recentEntries.Count == 0
            ? new Dictionary<DateTime, decimal>()
            : await db.SleepScores.AsNoTracking()
                .Where(score => score.UserId == userId && recentEntries.Contains(score.Date))
                .ToDictionaryAsync(score => score.Date, score => score.TotalScore, ct);
        var recentNights = recentEntries
            .Select(date => new RecentSleepNight(date, recentScores.TryGetValue(date, out var score) ? score : null))
            .ToList();
        var zone = TimeZones.Find(profile.Timezone) ?? TimeZoneInfo.Utc;
        var scores = db.SleepScores.AsNoTracking().Where(score => score.UserId == userId);
        var last = await scores.MaxAsync(score => (DateTime?)score.Date, ct);
        if (last is null)
            return new MemberDashboardViewModel(
                new SleepTrendsViewModel(days, [], 0, null, null),
                new MemberDashboardMetrics(null, null, null, null, profile.TargetSleepHours, null, null),
                recentNights,
                localizer[recentNights.Count == 0 ? "Dashboard.InsightNoNights" : "Dashboard.InsightNoScores"].Value);

        var first = last.Value.AddDays(1 - days);
        var previousStart = first.AddDays(-days);
        var current = await (
            from score in scores.Where(score => score.Date >= first && score.Date <= last)
            join night in db.SleepEntries.AsNoTracking().Where(night => night.UserId == userId)
                on score.Date equals night.Date into entries
            from night in entries.DefaultIfEmpty()
            select new { Score = score, Night = night }
        ).ToListAsync(ct);
        var mapped = current.ToDictionary(row => row.Score.Date, row =>
        {
            using var json = JsonDocument.Parse(row.Score.ComponentsJson);
            var routine = json.RootElement.TryGetProperty("routine", out var value) ? value : default;
            return new TrendPoint(row.Score.Date, row.Score.TotalScore,
                row.Night is null ? null : SleepScoring.MinutesAsleep(row.Night, zone),
                ReadDeviation(routine, "bedtimeStdDevMin"), ReadDeviation(routine, "wakeStdDevMin"));
        });
        var points = Enumerable.Range(0, days).Select(offset =>
        {
            var date = first.AddDays(offset);
            return mapped.GetValueOrDefault(date) ?? new TrendPoint(date, null, null, null, null);
        }).ToList();
        var previous = await scores.Where(score => score.Date >= previousStart && score.Date < first)
            .Select(score => (decimal?)score.TotalScore).AverageAsync(ct);
        var latestRow = current.Single(row => row.Score.Date == last.Value);
        var latest = latestRow.Score;
        var latestNight = latestRow.Night;
        var routine = ReadRoutine(latest.ComponentsJson);
        var metrics = new MemberDashboardMetrics(
            last.Value,
            latest.TotalScore,
            latest.HabitScore,
            latestNight is null ? null : (int)Math.Round(SleepScoring.MinutesAsleep(latestNight, zone), MidpointRounding.AwayFromZero),
            profile.TargetSleepHours,
            routine.Bedtime,
            routine.Wake);
        var trends = new SleepTrendsViewModel(days, points, mapped.Count,
            current.Average(row => (decimal?)row.Score.TotalScore), previous);
        var insight = localizer["Dashboard.InsightScore", latest.TotalScore.ToString("0")].Value;
        if (latest.HabitScore is null)
            insight += " " + localizer["Dashboard.InsightHabitMissing"].Value;
        return new MemberDashboardViewModel(trends, metrics, recentNights, insight);
    }

    private static double? ReadDeviation(JsonElement routine, string name) =>
        routine.ValueKind == JsonValueKind.Object && routine.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) ? number : null;

    private static (double? Bedtime, double? Wake) ReadRoutine(string componentsJson)
    {
        try
        {
            using var json = JsonDocument.Parse(componentsJson);
            if (!json.RootElement.TryGetProperty("routine", out var routine)) return (null, null);
            return (ReadDeviation(routine, "bedtimeStdDevMin"), ReadDeviation(routine, "wakeStdDevMin"));
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }
}
