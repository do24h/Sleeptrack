using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.


[Area("Admin")]
public class ReportsController : Controller
{
    // Écran 23 
    [HttpGet("admin/reports")]
    public IActionResult Index(string? q, int? id) => View(PreviewData.AdminReports(id));
}
