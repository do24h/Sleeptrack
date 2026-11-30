using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public class ReportsController(IReportService reports) : Controller
{
    // Écran 23 — US-53 : liste des rapports de tous les utilisateurs.
    [HttpGet("admin/reports")]
    public async Task<IActionResult> Index(string? q, int? id, CancellationToken ct, int page = 1) =>
        View(await reports.GetAdminAsync(q, id, page, ct));
}
