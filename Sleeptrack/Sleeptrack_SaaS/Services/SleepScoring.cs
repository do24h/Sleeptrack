using System.Text.Json;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public static class SleepScoring
{
    public static double MinutesInBed(DateTime bedtime, DateTime wakeTime, TimeZoneInfo zone)
    {
        return (TimeZoneInfo.ConvertTimeToUtc(wakeTime, zone) -
            TimeZoneInfo.ConvertTimeToUtc(bedtime, zone)).TotalMinutes;
    }

    public static double MinutesAsleep(SleepEntry entry, TimeZoneInfo zone)
    {
        var minutesInBed = zone.IsInvalidTime(entry.Bedtime) || zone.IsInvalidTime(entry.WakeTime)
            ? (entry.WakeTime - entry.Bedtime).TotalMinutes
            : MinutesInBed(entry.Bedtime, entry.WakeTime, zone);
        return Math.Max(0, minutesInBed - entry.SleepOnsetMinutes - entry.Awakenings * 5);
    }

    public static void Update(SleepScore score, SleepEntry entry, IReadOnlyList<SleepEntry> window,
        decimal targetHours, TimeZoneInfo zone)
    {
        var asleep = MinutesAsleep(entry, zone);
        var inBed = asleep > 0 ? asleep + entry.SleepOnsetMinutes + entry.Awakenings * 5 : 0;
        var targetMinutes = (double)targetHours * 60;
        var difference = Math.Abs(asleep - targetMinutes);
        var efficiency = inBed > 0 ? asleep / inBed : 0;
        var subjective = entry.QualityRating * 1.5;
        var efficiencyPoints = Math.Clamp((efficiency - 0.65) * 40, 0, 10);
        var refreshment = entry.RefreshmentRating * 0.5;
        var insufficientData = window.Count < 3;
        var bedtimeDeviation = insufficientData ? (double?)null : Deviation(window.Select(n => n.Bedtime));
        var wakeDeviation = insufficientData ? (double?)null : Deviation(window.Select(n => n.WakeTime));
        var bedtimePoints = bedtimeDeviation is double bed ? RoutinePoints(bed) : 7.5;
        var wakePoints = wakeDeviation is double wake ? RoutinePoints(wake) : 7.5;

        score.DurationScore = asleep == 0 ? 0 : difference switch
        {
            <= 30 => 40, <= 60 => 32, <= 90 => 24, <= 120 => 16, <= 180 => 8, _ => 0
        };
        score.QualityScore = Round(subjective + efficiencyPoints + refreshment);
        score.RoutineScore = Round(bedtimePoints + wakePoints);
        score.TotalScore = score.DurationScore + score.QualityScore + score.RoutineScore;
        score.ComponentsJson = JsonSerializer.Serialize(new
        {
            duration = new { actualMinutes = asleep, targetMinutes, gapMinutes = difference, score = score.DurationScore },
            quality = new { subjective, efficiency = Math.Round(efficiencyPoints, 1), refreshment, efficiencyRatio = efficiency, score = score.QualityScore },
            routine = new { bedtimeStdDevMin = bedtimeDeviation, wakeStdDevMin = wakeDeviation, bedtimeScore = Math.Round(bedtimePoints, 1), wakeScore = Math.Round(wakePoints, 1),
                insufficientData, score = score.RoutineScore },
            algorithmVersion = 1
        });
    }

    private static decimal Round(double value) => Math.Round((decimal)value, 0, MidpointRounding.AwayFromZero);

    private static double RoutinePoints(double deviation) => Math.Clamp((90 - deviation) / 5, 0, 15);

    private static double Deviation(IEnumerable<DateTime> times)
    {
        var minutes = times.Select(time => (time.TimeOfDay.TotalMinutes + 720) % 1440).ToArray();
        var mean = minutes.Average();
        return Math.Sqrt(minutes.Average(value => (value - mean) * (value - mean)));
    }
}
