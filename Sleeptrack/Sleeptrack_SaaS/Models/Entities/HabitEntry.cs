namespace Sleeptrack_SaaS.Models.Entities;

/// <summary>Habitudes d'une journée (une entrée par jour).</summary>
public class HabitEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime Date { get; set; }
    /// <summary>Heure de la dernière caféine (null = aucune).</summary>
    public TimeSpan? CaffeineLastTime { get; set; }
    public int AlcoholDrinks { get; set; }
    public int ScreenMinutesBeforeBed { get; set; }
    public int ExerciseMinutes { get; set; }
    /// <summary>Niveau de stress, de 1 à 10.</summary>
    public int StressLevel { get; set; }
    public int NapMinutes { get; set; }
    public string? Notes { get; set; }
}
