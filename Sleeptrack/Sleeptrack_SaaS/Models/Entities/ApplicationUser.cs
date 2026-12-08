using Microsoft.AspNetCore.Identity;

namespace Sleeptrack_SaaS.Models.Entities;

public class ApplicationUser : IdentityUser
{
    public DateTime DateOfBirth { get; set; }
    public string Timezone { get; set; } = "America/Toronto";
    public decimal TargetSleepHours { get; set; } = 8;
    public string? Goal { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletionScheduledAtUtc { get; set; }
    public bool DeletionWasLocked { get; set; }
    public DateTime? SensitiveDataConsentAt { get; set; }
    public DateTime? MedicalDisclaimerAcknowledgedAt { get; set; }
    public string? PasswordResetCodeHash { get; set; }
    public DateTime? PasswordResetCodeExpiresAtUtc { get; set; }
    public int PasswordResetCodeAttempts { get; set; }

    public ICollection<SleepEntry> SleepEntries { get; set; } = new List<SleepEntry>();
    public ICollection<HabitEntry> HabitEntries { get; set; } = new List<HabitEntry>();
    public ICollection<SleepScore> SleepScores { get; set; } = new List<SleepScore>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
    public ICollection<CreditTransaction> CreditTransactions { get; set; } = new List<CreditTransaction>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<Article> Articles { get; set; } = new List<Article>();
}
