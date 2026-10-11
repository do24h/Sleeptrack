using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class CreditsController : Controller
{
    [HttpGet("credits")]
    public IActionResult Index() => View();

    [HttpGet("credits/success")]
    public IActionResult Success() => View();

    [HttpGet("credits/cancel")]
    public IActionResult Cancel() => View();
}
