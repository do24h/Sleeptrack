using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.


[Area("Admin"), Authorize(Roles = "Administrator")]
public class ReportsController : Controller
{
    // Écran 23 
    [HttpGet("admin/reports")]
    public IActionResult Index(string? q, int? id) => View(PreviewData.AdminReports(id));
}
