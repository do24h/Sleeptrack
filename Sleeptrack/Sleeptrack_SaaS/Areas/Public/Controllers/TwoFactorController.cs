using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class TwoFactorController : Controller
{
    [HttpGet("2fa/login")]
    public IActionResult Login() => View();
}