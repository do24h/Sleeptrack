using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.

[Area("Admin"), Authorize(Roles = "Administrator")]
public class DashboardController : Controller
{
    [HttpGet("admin")]
    public IActionResult Index() => View();
}
