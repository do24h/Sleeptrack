using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class ForgotPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    /// <summary>Code de vérification à usage unique reçu par courriel.</summary>
    [Required, StringLength(6, MinimumLength = 6), RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

/// <summary>Code à 6 chiffres demandé à la connexion (2FA).</summary>
public class VerifyTwoFactorViewModel : IValidatableObject
{
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
    public bool RememberMachine { get; set; }
    public bool RememberMe { get; set; }
    public string? RecoveryCode { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(RecoveryCode) && !System.Text.RegularExpressions.Regex.IsMatch(Code ?? "", @"^\d{6}$"))
            yield return new ValidationResult("Entrez un code à 6 chiffres ou un code de récupération.", [nameof(Code)]);
    }
}

/// <summary>Activation de la 2FA (page Settings/TwoFactor).</summary>
public class EnableTwoFactorViewModel
{
    public bool IsEnabled { get; set; }
    public string SharedKey { get; set; } = string.Empty;
    public string QrCodeUri { get; set; } = string.Empty;

    [Required, StringLength(6, MinimumLength = 6), RegularExpression(@"^\d{6}$", ErrorMessage = "Entrez les 6 chiffres.")]
    public string Code { get; set; } = string.Empty;

    public List<string> RecoveryCodes { get; set; } = new();
}

public class DeleteAccountViewModel
{
    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
    [Range(typeof(bool), "true", "true", ErrorMessage = "Confirmez la suppression de votre compte.")]
    public bool Confirm { get; set; }
}

public class ProfileViewModel
{
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Required, StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Range(4, 12)]
    public decimal TargetSleepHours { get; set; } = 8;

    [StringLength(200)]
    public string? Goal { get; set; }

    // Lecture seule (carte « Mon compte »)
    public string Role { get; set; } = "Utilisateur";
    public DateTime CreatedAt { get; set; }
    public int CreditBalance { get; set; }
    public int SleepEntriesCount { get; set; }
    public int ReportsCount { get; set; }
}

/// <summary>
/// Préférences d'affichage. Le cahier n'a pas de colonne pour elles : on peut les garder
/// dans un cookie, ou ajouter ces champs à ApplicationUser (extension).
/// </summary>
public class PreferencesViewModel
{
    [Display(Name = "Settings.Theme"), RegularExpression("^(light|dark|auto)$", ErrorMessage = "Settings.InvalidTheme")]
    public string Theme { get; set; } = "light";

    [Display(Name = "Settings.Banner"), RegularExpression("^(rose|night|dawn)$", ErrorMessage = "Settings.InvalidBanner")]
    public string Banner { get; set; } = "rose";

    [Display(Name = "Settings.ShowClock")]
    public bool ShowClock { get; set; } = true;

    [Display(Name = "Settings.ClockFormat"), RegularExpression("^(12|24)$", ErrorMessage = "Settings.InvalidClockFormat")]
    public string ClockFormat { get; set; } = "24";

    [Display(Name = "Settings.Timezone"), Required, StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Display(Name = "Settings.TimezoneAuto")]
    public bool UseDeviceTimezone { get; set; }

    [Display(Name = "Settings.Language"), RegularExpression("^(fr|en|es)$", ErrorMessage = "Settings.InvalidLanguage")]
    public string Language { get; set; } = "fr";
}
