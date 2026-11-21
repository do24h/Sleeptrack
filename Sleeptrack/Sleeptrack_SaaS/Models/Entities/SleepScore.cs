namespace Sleeptrack_SaaS.Models.Entities;

/// <summary>Score calculé par le moteur C# (jamais par l'IA). Un score par utilisateur et par jour.</summary>
public class SleepScore
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime Date { get; set; }
    /// <summary>0 à 40.</summary>
    public decimal DurationScore { get; set; }
    /// <summary>0 à 30.</summary>
    public decimal QualityScore { get; set; }
    /// <summary>0 à 30 (régularité sur 14 jours).</summary>
    public decimal RoutineScore { get; set; }
    /// <summary>0 à 100 = durée + qualité + régularité.</summary>
    public decimal TotalScore { get; set; }
    /// <summary>Détail du calcul (efficacité, écarts-types, etc.) en JSON.</summary>
    public string ComponentsJson { get; set; } = "{}";
    /// <summary>0 à 100, informatif. Null s'il n'y a pas d'habitudes ce jour-là.</summary>
    public decimal? HabitScore { get; set; }
}
