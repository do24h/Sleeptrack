using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.


[Area("Admin"), Authorize(Roles = "Administrator")]
public class CreditsController : Controller
{
    // Écran 24
    [HttpGet("admin/credits")]
    public IActionResult Index() => View(PreviewData.AdminCredits());
}
