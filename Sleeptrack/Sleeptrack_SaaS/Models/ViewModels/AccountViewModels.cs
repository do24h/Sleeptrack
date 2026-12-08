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

    // Code de vérification à usage unique reçu par courriel.
    [Required, StringLength(6, MinimumLength = 6), RegularExpression(@"^\d{6}$")]
    public string Code { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

// Code à 6 chiffres demandé à la connexion (2FA).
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

// Activation de la 2FA (page Settings/TwoFactor).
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

    [StringLength(100)]
    public string? Name { get; set; }

    [Required(ErrorMessage = "Validation.DateOfBirthRequired"), DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Range(4, 12, ErrorMessage = "Validation.TargetSleepHoursRange")]
    public decimal TargetSleepHours { get; set; } = 8;

    [StringLength(200, ErrorMessage = "Validation.GoalMaxLength")]
    public string? Goal { get; set; }

    // Valeur d'information, affichée en lecture seule dans le profil.
    public DateTime CreatedAt { get; set; }
    public int CreditBalance { get; set; }
}

// Préférences d'affichage. Le cahier n'a pas de colonne pour elles : on peut les garder
// dans un cookie, ou ajouter ces champs à ApplicationUser (extension).
public class PreferencesViewModel
{
    [Display(Name = "Settings.Theme"), RegularExpression("^(light|dark|auto)$", ErrorMessage = "Settings.InvalidTheme")]
    public string Theme { get; set; } = "light";

    [Display(Name = "Settings.Banner"), RegularExpression("^(rose|night|dawn)$", ErrorMessage = "Settings.InvalidBanner")]
    public string Banner { get; set; } = "rose";

    [RegularExpression("^(match|rose|night|dawn)$", ErrorMessage = "Settings.InvalidBanner")]
    public string ClockColor { get; set; } = "match";

    [Display(Name = "Settings.ShowClock")]
    public bool ShowClock { get; set; } = true;

    [Display(Name = "Settings.ClockFormat"), RegularExpression("^(12|24)$", ErrorMessage = "Settings.InvalidClockFormat")]
    public string ClockFormat { get; set; } = "24";

    [Display(Name = "Settings.Timezone")]
    [Required(ErrorMessage = "Validation.TimezoneRequired"), StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Display(Name = "Settings.TimezoneAuto")]
    public bool UseDeviceTimezone { get; set; }

    // Le contrôleur valide la langue selon les cultures proposées.
    [Display(Name = "Settings.Language")]
    public string Language { get; set; } = "fr-CA";

    // US-42 — code ISO de la devise, ou « auto » pour qu'elle suive la langue.
    [Display(Name = "Settings.Currency")]
    public string Currency { get; set; } = Currencies.FollowLanguage;
}
