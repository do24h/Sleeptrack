namespace Sleeptrack_SaaS.Models.Entities;

// Score calculé par le moteur C# (jamais par l'IA). Un score par utilisateur et par jour.
public class SleepScore
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime Date { get; set; }
    // 0 à 40.
    public decimal DurationScore { get; set; }
    // 0 à 30.
    public decimal QualityScore { get; set; }
    // 0 à 30 (régularité sur 14 jours).
    public decimal RoutineScore { get; set; }
    // 0 à 100 = durée + qualité + régularité.
    public decimal TotalScore { get; set; }
    // Détail du calcul (efficacité, écarts-types, etc.) en JSON.
    public string ComponentsJson { get; set; } = "{}";
    // 0 à 100, informatif. Null s'il n'y a pas d'habitudes ce jour-là.
    public decimal? HabitScore { get; set; }
}
