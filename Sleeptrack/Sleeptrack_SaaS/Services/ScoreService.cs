using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public interface IScoreService
{
    Task RecalculateAsync(string userId, DateTime date, DateTime? previousDate,
        TimeZoneInfo zone, CancellationToken ct = default);

    Task RecalculateHabitScoreAsync(string userId, DateTime date, HabitEntry? habits,
        TimeZoneInfo zone, CancellationToken ct = default);
}

public class ScoreService(AppDbContext db) : IScoreService
{
    public const int WindowDays = 13;

    public async Task RecalculateAsync(string userId, DateTime date, DateTime? previousDate,
        TimeZoneInfo zone, CancellationToken ct = default)
    {
        var dates = new[] { date.Date, (previousDate ?? date).Date };
        var first = dates.Min();
        var last = dates.Max().AddDays(WindowDays);
        var windowStart = first.AddDays(-WindowDays);

        var entries = await db.SleepEntries.AsNoTracking()
            .Where(night => night.UserId == userId && night.Date >= windowStart && night.Date <= last)
            .OrderBy(night => night.Date)
            .ToListAsync(ct);

        var scores = await db.SleepScores
            .Where(score => score.UserId == userId && score.Date >= first && score.Date <= last)
            .ToDictionaryAsync(score => score.Date, ct);

        var target = await db.Users
            .Where(user => user.Id == userId)
            .Select(user => user.TargetSleepHours)
            .SingleAsync(ct);

        var habits = await db.HabitEntries.AsNoTracking()
            .Where(habit => habit.UserId == userId && habit.Date >= first && habit.Date <= last)
            .ToDictionaryAsync(habit => habit.Date, ct);

        foreach (var night in entries.Where(night =>
            dates.Any(day => night.Date >= day && night.Date <= day.AddDays(WindowDays))))
        {
            if (!scores.TryGetValue(night.Date, out var score))
            {
                score = new SleepScore { UserId = userId, Date = night.Date };
                db.SleepScores.Add(score);
            }

            var window = entries
                .Where(item => item.Date >= night.Date.AddDays(-WindowDays) && item.Date <= night.Date)
                .ToList();

            SleepScoring.Update(score, night, window, target, zone);
            score.HabitScore = HabitScoring.Calculate(habits.GetValueOrDefault(night.Date), night.Bedtime, zone);
        }

        var existingDates = entries.Select(night => night.Date).ToHashSet();
        foreach (var day in dates.Distinct())
        {
            if (!existingDates.Contains(day) && scores.TryGetValue(day, out var orphan))
                db.SleepScores.Remove(orphan);
        }
    }

    public async Task RecalculateHabitScoreAsync(string userId, DateTime date, HabitEntry? habits,
        TimeZoneInfo zone, CancellationToken ct = default)
    {
        var day = date.Date;

        var score = await db.SleepScores
            .SingleOrDefaultAsync(item => item.UserId == userId && item.Date == day, ct);

        if (score is null) return;

        if (habits is null)
        {
            score.HabitScore = null;
            return;
        }

        var bedtime = await db.SleepEntries
            .Where(night => night.UserId == userId && night.Date == day)
            .Select(night => (DateTime?)night.Bedtime)
            .SingleOrDefaultAsync(ct);

        score.HabitScore = HabitScoring.Calculate(habits, bedtime, zone);
    }
}
