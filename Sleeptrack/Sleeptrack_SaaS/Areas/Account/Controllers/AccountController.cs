using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Account.Controllers;

[Area("Account")]
public class AccountController : Controller
{
    [HttpGet("login")]
    public IActionResult Login() => View();

    [HttpGet("register")]
    public IActionResult Register() => View();

    [HttpGet("forgot-password")]
    public IActionResult ForgotPassword() => View();

    [HttpGet("reset-password")]
    public IActionResult ResetPassword() => View();

    [HttpGet("confirm-email")]
    public IActionResult ConfirmEmail() => View();
}
