namespace Sleeptrack_SaaS.Models.Entities;

// Une nuit de sommeil saisie par l'utilisateur (une entrée par nuit).
public class SleepEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    // Date de la nuit (date seulement, sans heure).
    public DateTime Date { get; set; }
    public DateTime Bedtime { get; set; }
    public DateTime WakeTime { get; set; }
    public int SleepOnsetMinutes { get; set; }
    public int Awakenings { get; set; }
    // Qualité ressentie, de 1 à 10.
    public int QualityRating { get; set; }
    // Sensation de repos au réveil, de 1 à 10.
    public int RefreshmentRating { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
