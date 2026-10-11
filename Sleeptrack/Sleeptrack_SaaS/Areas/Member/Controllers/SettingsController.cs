using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class SettingsController : Controller
{
    [HttpGet("settings/profile")]
    public IActionResult Profile() => View();

    [HttpGet("settings/preferences")]
    public IActionResult Preferences() => View();

    [HttpGet("settings/2fa")]
    public IActionResult TwoFactor() => View();
}
