using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
[Area("Member"), Authorize(Roles = AppRoles.User)]
public class ReportsController(IReportService reports) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Écran 17 — US-41 : historique des rapports.
    [HttpGet("reports")]
    public async Task<IActionResult> Index(CancellationToken ct, bool insufficient = false) =>
        View(await reports.GetIndexAsync(UserId, insufficient, ct));

    // US-37 : génération, un crédit par rapport.
    [HttpPost("reports/generate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(GenerateReportViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var model = await reports.GetIndexAsync(UserId, false, ct);
            model.Form = form;
            return View(nameof(Index), model);
        }

        var result = await reports.GenerateAsync(UserId, form.Start, form.End, ct);

        switch (result.Status)
        {
            case ReportStatus.Created:
                return RedirectToAction(nameof(Details), new { id = result.ReportId });

            case ReportStatus.InsufficientCredits:
                return RedirectToAction(nameof(Index), new { insufficient = true });

            default:
                TempData["ReportNotice"] =
                    "Aucune nuit enregistrée sur cette période : aucun crédit n'a été débité.";
                return RedirectToAction(nameof(Index));
        }
    }

    // Écran 18 — US-38 : décomposition, tendances et recommandations.
    [HttpGet("reports/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await reports.GetDetailsAsync(UserId, id, ct);
        return model is null ? NotFound() : View(model);
    }

    // PDF et envoi par courriel : US-39 et US-40, phase 9.
    [HttpGet("reports/{id:int}/pdf")]
    public IActionResult Download(int id) =>
        Content("Le PDF sera disponible après le branchement de QuestPDF (phase 9).");

    [HttpPost("reports/{id:int}/email")]
    public IActionResult Email(int id) => RedirectToAction(nameof(Details), new { id });
}
