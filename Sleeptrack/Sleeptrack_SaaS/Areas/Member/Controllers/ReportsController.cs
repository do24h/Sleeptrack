using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
[Area("Member"), Authorize(Roles = AppRoles.User)]
public class ReportsController(
    IReportService reports,
    IReportPdfService pdf,
    IReportMailer mailer,
    IStringLocalizer<SharedResource> localizer) : Controller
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

    // ---------------- US-39 : téléchargement du PDF ----------------
    //
    // GetDetailsAsync filtre sur l'utilisateur : un membre qui devine le numéro d'un
    // rapport voisin obtient un 404, pas le sommeil de quelqu'un d'autre.
    [HttpGet("reports/{id:int}/pdf")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var model = await reports.GetDetailsAsync(UserId, id, ct);
        if (model is null) return NotFound();

        return File(pdf.Render(model), "application/pdf", pdf.FileName(model));
    }

    // ---------------- US-40 : envoi par courriel ----------------
    [HttpPost("reports/{id:int}/email")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Email(int id, CancellationToken ct)
    {
        var model = await reports.GetDetailsAsync(UserId, id, ct);
        if (model is null) return NotFound();

        var destinataire = string.IsNullOrWhiteSpace(model.UserEmail) ? model.Email : model.UserEmail;

        var sujet = localizer["Reports.EmailSubject", model.RangeLabel].Value;
        var corps = $"<p>{WebUtility.HtmlEncode(localizer["Reports.EmailBody", model.RangeLabel].Value)}</p>"
                  + $"<p style=\"color:#53615c;font-size:12px\">{WebUtility.HtmlEncode(localizer["Reports.Disclaimer"].Value)}</p>";

        var envoye = await mailer.SendReportAsync(
            destinataire, sujet, corps, pdf.Render(model), pdf.FileName(model), ct);

        TempData["ReportNotice"] = envoye
            ? localizer["Reports.EmailSent", destinataire].Value
            : localizer["Reports.EmailFailed"].Value;

        return RedirectToAction(nameof(Details), new { id });
    }
}
