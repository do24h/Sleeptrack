using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class RegisterViewModel : IValidatableObject
{
    [Display(Name = "Register.Email")]
    [Required(ErrorMessage = "Validation.EmailRequired"), EmailAddress(ErrorMessage = "Validation.EmailInvalid")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Register.Password")]
    [Required(ErrorMessage = "Validation.PasswordRequired"), DataType(DataType.Password), MinLength(8, ErrorMessage = "Validation.PasswordMinLength")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Register.ConfirmPassword")]
    [Required(ErrorMessage = "Validation.ConfirmPasswordRequired"), DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Register.PasswordMismatch")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Display(Name = "Register.DateOfBirth")]
    [Required(ErrorMessage = "Validation.DateOfBirthRequired"), DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }

    [Display(Name = "Register.Timezone")]
    [Required(ErrorMessage = "Validation.TimezoneRequired"), StringLength(64)]
    public string Timezone { get; set; } = "America/Toronto";

    [Display(Name = "Register.TargetSleepHours")]
    [Required(ErrorMessage = "Validation.TargetSleepHoursRequired"), Range(4, 12, ErrorMessage = "Validation.TargetSleepHoursRange")]
    public decimal TargetSleepHours { get; set; } = 8;

    [Display(Name = "Register.Goal")]
    [Required(ErrorMessage = "Validation.GoalRequired"), StringLength(200, ErrorMessage = "Validation.GoalMaxLength")]
    public string Goal { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Register.ConsentRequired")]
    public bool ConsentData { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "Register.MedicalNoticeRequired")]
    public bool AcknowledgeNotMedical { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DateOfBirth == default)
            yield return new ValidationResult("Validation.DateOfBirthRequired", [nameof(DateOfBirth)]);
        else if (DateOfBirth.Date >= DateTime.UtcNow.Date)
            yield return new ValidationResult("Validation.DateOfBirthPast", [nameof(DateOfBirth)]);

        var timeZones = new[] { "America/Toronto", "America/Halifax", "America/Vancouver", "Europe/Paris", "UTC" };
        if (!timeZones.Contains(Timezone, StringComparer.Ordinal))
            yield return new ValidationResult("Validation.TimezoneInvalid", [nameof(Timezone)]);
    }
}
