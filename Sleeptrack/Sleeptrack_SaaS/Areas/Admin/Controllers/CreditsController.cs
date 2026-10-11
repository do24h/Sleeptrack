using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.

[Area("Admin")]
public class CreditsController : Controller
{
    [HttpGet("admin/credits")]
    public IActionResult Index() => View();
}
