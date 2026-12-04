using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public class ReportsController(IReportService reports, IReportPdfService pdf) : Controller
{
    // Écran 23 — US-53 : liste des rapports de tous les utilisateurs.
    [HttpGet("admin/reports")]
    public async Task<IActionResult> Index(string? q, int? id, CancellationToken ct, int page = 1) =>
        View(await reports.GetAdminAsync(q, id, page, ct));

    // US-39 — téléchargement du PDF depuis l'administration.
    //
    // Les deux liens de la page pointaient vers l'action de la zone Member, protégée
    // par [Authorize(Roles = AppRoles.User)] : un administrateur, qui n'a pas ce rôle,
    // recevait un refus d'accès. Et même avec le bon rôle il aurait obtenu un 404,
    // parce que l'action membre ne retrouve que les rapports de l'appelant.
    [HttpGet("admin/reports/{id:int}/pdf")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var model = await reports.GetAnyDetailsAsync(id, ct);
        if (model is null) return NotFound();

        return File(pdf.Render(model), "application/pdf", pdf.FileName(model));
    }
}
