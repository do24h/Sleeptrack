using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public static class HabitScoring
{
    public static int? Calculate(HabitEntry? habits, DateTime? bedtime, TimeZoneInfo zone)
    {
        if (habits is null) return null;

        var caffeine = 0;
        if (habits.CaffeineLastTime is TimeSpan time && bedtime is DateTime bed)
        {
            var lastCaffeine = habits.Date.Date.Add(time);
            var hours = zone.IsInvalidTime(lastCaffeine) || zone.IsInvalidTime(bed)
                ? (bed - lastCaffeine).TotalHours
                : (TimeZoneInfo.ConvertTimeToUtc(bed, zone) -
                    TimeZoneInfo.ConvertTimeToUtc(lastCaffeine, zone)).TotalHours;
            caffeine = hours switch { >= 8 => 0, >= 6 => 5, >= 4 => 10, _ => 20 };
        }

        var alcohol = habits.AlcoholDrinks switch { <= 0 => 0, 1 => 5, 2 => 10, _ => 20 };
        var screen = habits.ScreenMinutesBeforeBed switch { <= 30 => 0, <= 60 => 5, <= 120 => 10, _ => 15 };
        var exercise = habits.ExerciseMinutes < 20 ? 10 : 0;
        var stress = habits.StressLevel switch { <= 3 => 0, <= 6 => 5, <= 8 => 10, _ => 15 };
        var naps = habits.NapMinutes switch { <= 30 => 0, <= 60 => 5, _ => 10 };

        return 100 - caffeine - alcohol - screen - exercise - stress - naps;
    }
}
