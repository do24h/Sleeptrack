using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class LoginViewModel
{
    [Display(Name = "Register.Email")]
    [Required(ErrorMessage = "Validation.EmailRequired"), EmailAddress(ErrorMessage = "Validation.EmailInvalid")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Register.Password")]
    [Required(ErrorMessage = "Validation.PasswordRequired"), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}
