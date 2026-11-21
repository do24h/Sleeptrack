namespace Sleeptrack_SaaS.Models.ViewModels;

public class ScoreBreakdownViewModel
{
    public DateTime Date { get; set; }
    public decimal DurationScore { get; set; }   // /40
    public decimal QualityScore { get; set; }    // /30
    public decimal RoutineScore { get; set; }    // /30
    public decimal TotalScore { get; set; }      // /100
    public decimal? HabitScore { get; set; }     // /100, informatif
}

public class TrendPointViewModel
{
    public DateTime Date { get; set; }
    public decimal TotalScore { get; set; }
    public decimal DurationHours { get; set; }
    public int BedtimeMinutes { get; set; }      // minutes depuis minuit
    public int WakeMinutes { get; set; }
}

public class RecentNightViewModel
{
    public DateTime Date { get; set; }
    public decimal TotalScore { get; set; }
}

public class DashboardViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public ScoreBreakdownViewModel? Latest { get; set; }
    public TimeSpan? LastDuration { get; set; }
    public decimal TargetSleepHours { get; set; } = 8;
    public DateTime? LastBedtime { get; set; }
    public DateTime? LastWakeTime { get; set; }
    /// <summary>Écart moyen des horaires sur 14 jours, en minutes.</summary>
    public int? RegularityMinutes { get; set; }
    public int TrendDays { get; set; } = 7;     // 7, 30 ou 90
    public List<TrendPointViewModel> Trend { get; set; } = new();
    public List<RecentNightViewModel> RecentNights { get; set; } = new();
    /// <summary>Résumé narratif généré par l'IA à partir des scores déjà calculés.</summary>
    public string? AiSummary { get; set; }
}
