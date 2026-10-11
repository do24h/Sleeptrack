using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class DashboardController : Controller
{
    [HttpGet("dashboard")]
    public IActionResult Index() => View();
}
