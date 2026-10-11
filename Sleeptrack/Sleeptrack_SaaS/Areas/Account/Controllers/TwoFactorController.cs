using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Account.Controllers;

[Area("Account")]
public class TwoFactorController : Controller
{
    [HttpGet("2fa/login")]
    public IActionResult Login() => View();
}
