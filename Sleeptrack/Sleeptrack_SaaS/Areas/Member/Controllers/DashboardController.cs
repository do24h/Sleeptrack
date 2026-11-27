using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member")]
[Authorize]
public class DashboardController(AppDbContext db, ICurrentUser user, IUserClock clock) : Controller
{
    [HttpGet("tableau-de-bord")]
    public async Task<IActionResult> Index(int days = 7, CancellationToken ct = default)
    {
        if (days is not (7 or 30 or 90)) days = 7;
        var userId = await user.GetUserIdAsync(ct);
        var scores = db.SleepScores.AsNoTracking().Where(score => score.UserId == userId);
        var last = await scores.MaxAsync(score => (DateTime?)score.Date, ct);
        if (last is null) return View(new SleepTrendsViewModel(days, [], 0, null, null));

        var first = last.Value.AddDays(1 - days);
        var previousStart = first.AddDays(-days);
        var current = await (
            from score in scores.Where(score => score.Date >= first && score.Date <= last)
            join night in db.SleepEntries.AsNoTracking().Where(night => night.UserId == userId)
                on score.Date equals night.Date into entries
            from night in entries.DefaultIfEmpty()
            select new { Score = score, Night = night }
        ).ToListAsync(ct);
        var zone = await clock.GetTimeZoneAsync(ct);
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
        return View(new SleepTrendsViewModel(days, points, mapped.Count,
            current.Average(row => (decimal?)row.Score.TotalScore), previous));
    }

    private static double? ReadDeviation(JsonElement routine, string name) =>
        routine.ValueKind == JsonValueKind.Object && routine.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) ? number : null;
}
