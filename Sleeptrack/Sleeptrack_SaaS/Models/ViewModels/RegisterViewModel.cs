using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class RegisterViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Required, StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Range(4, 12)]
    public decimal TargetSleepHours { get; set; } = 8;

    [StringLength(200)]
    public string? Goal { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Le consentement est obligatoire.")]
    public bool ConsentData { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Cette confirmation est obligatoire.")]
    public bool AcknowledgeNotMedical { get; set; }
}
