using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Hubs;

namespace Sleeptrack_SaaS.Services;

public sealed class ScoreUpdatePublisher(AppDbContext db, IHubContext<DashboardHub, IDashboardClient> hub,
    ILogger<ScoreUpdatePublisher> logger)
{
    public Task PublishNightAsync(string userId, DateTime date, DateTime? previousDate, TimeZoneInfo zone) =>
        PublishAsync(userId, date, previousDate, ScoreService.WindowDays, zone);

    public Task PublishHabitAsync(string userId, DateTime date, DateTime? previousDate, TimeZoneInfo zone) =>
        PublishAsync(userId, date, previousDate, 0, zone);

    private async Task PublishAsync(string userId, DateTime date, DateTime? previousDate, int windowDays,
        TimeZoneInfo zone)
    {
        try
        {
            var first = date.Date;
            var second = previousDate?.Date ?? first;
            var firstEnd = first.AddDays(windowDays);
            var secondEnd = second.AddDays(windowDays);
            var scores = await db.SleepScores.AsNoTracking()
                .Where(score => score.UserId == userId &&
                    ((score.Date >= first && score.Date <= firstEnd) ||
                     (score.Date >= second && score.Date <= secondEnd)))
                .ToDictionaryAsync(score => score.Date);
            var habits = await db.HabitEntries.AsNoTracking()
                .Where(habit => habit.UserId == userId && (habit.Date == first || habit.Date == second))
                .ToDictionaryAsync(habit => habit.Date);

            var updates = scores.Keys.Append(first).Append(second).Distinct().Order()
                .Select(day =>
                {
                    var score = scores.GetValueOrDefault(day);
                    var habitScore = score is null
                        ? HabitScoring.Calculate(habits.GetValueOrDefault(day), null, zone)
                        : score.HabitScore;
                    return new ScoreUpdate(DateOnly.FromDateTime(day), score?.DurationScore, score?.QualityScore,
                        score?.RoutineScore, score?.TotalScore, habitScore);
                }).ToList();

            await hub.Clients.User(userId).ScoresUpdated(updates);
        }
        catch (Exception exception)
        {
            // La transaction est déjà validée. Une erreur de diffusion ne doit pas faire échouer la saisie.
            logger.LogWarning(exception, "Impossible de diffuser les scores enregistrés.");
        }
    }
}
