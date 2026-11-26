using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class ReportsController : Controller
{
    // Écran 23 
    [HttpGet("admin/reports")]
    public IActionResult Index(string? q, int? id) => View(PreviewData.AdminReports(id));
}
