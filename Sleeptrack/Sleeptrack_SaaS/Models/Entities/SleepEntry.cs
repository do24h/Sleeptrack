namespace Sleeptrack_SaaS.Models.Entities;

/// <summary>Une nuit de sommeil saisie par l'utilisateur (une entrée par nuit).</summary>
public class SleepEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    /// <summary>Date de la nuit (date seulement, sans heure).</summary>
    public DateTime Date { get; set; }
    public DateTime Bedtime { get; set; }
    public DateTime WakeTime { get; set; }
    public int SleepOnsetMinutes { get; set; }
    public int Awakenings { get; set; }
    /// <summary>Qualité ressentie, de 1 à 10.</summary>
    public int QualityRating { get; set; }
    /// <summary>Sensation de repos au réveil, de 1 à 10.</summary>
    public int RefreshmentRating { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
