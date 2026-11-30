using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack.Tests;

internal static class TestData
{
    public static readonly TimeZoneInfo Zone = TimeZoneInfo.Utc;

    public static readonly DateTime Day = new(2026, 1, 10);

    public const decimal TargetHours = 8m;

    public static SleepEntry Night(
        double minutesInBed,
        int onset = 0,
        int awakenings = 0,
        int quality = 5,
        int refreshment = 5,
        int bedHour = 23,
        int dayOffset = 0)
    {
        var date = Day.AddDays(dayOffset);
        var bedtime = date.Date.AddHours(bedHour);

        return new SleepEntry
        {
            UserId = "test-user",
            Date = date.Date,
            Bedtime = bedtime,
            WakeTime = bedtime.AddMinutes(minutesInBed),
            SleepOnsetMinutes = onset,
            Awakenings = awakenings,
            QualityRating = quality,
            RefreshmentRating = refreshment
        };
    }

    public static SleepScore Score() => new() { UserId = "test-user", Date = Day.Date };

    public static HabitEntry Habits(
        TimeSpan? caffeine = null,
        int alcohol = 0,
        int screen = 30,
        int exercise = 20,
        int stress = 3,
        int naps = 30)
        => new()
        {
            UserId = "test-user",
            Date = Day.Date,
            CaffeineLastTime = caffeine,
            AlcoholDrinks = alcohol,
            ScreenMinutesBeforeBed = screen,
            ExerciseMinutes = exercise,
            StressLevel = stress,
            NapMinutes = naps
        };

    public static DateTime Bedtime(int hour) => Day.Date.AddHours(hour);
}
