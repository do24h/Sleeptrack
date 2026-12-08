namespace Sleeptrack_SaaS.Models.Entities;

// Habitudes d'une journée (une entrée par jour).
public class HabitEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public DateTime Date { get; set; }
    // Heure de la dernière caféine (null = aucune).
    public TimeSpan? CaffeineLastTime { get; set; }
    public int AlcoholDrinks { get; set; }
    public int ScreenMinutesBeforeBed { get; set; }
    public int ExerciseMinutes { get; set; }
    // Niveau de stress, de 1 à 10.
    public int StressLevel { get; set; }
    public int NapMinutes { get; set; }
    public string? Notes { get; set; }
}
