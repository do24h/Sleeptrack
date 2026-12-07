using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public class ReportsController(IReportService reports, IReportPdfService pdf) : Controller
{
    [HttpGet("admin/reports")]
    public async Task<IActionResult> Index(string? q, int? id, CancellationToken ct, int page = 1) =>
        View(await reports.GetAdminAsync(q, id, page, ct));

    // L’action admin peut accéder aux rapports de tous les utilisateurs.
    [HttpGet("admin/reports/{id:int}/pdf")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var model = await reports.GetAnyDetailsAsync(id, ct);
        if (model is null) return NotFound();

        return File(pdf.Render(model), "application/pdf", pdf.FileName(model));
    }
}
