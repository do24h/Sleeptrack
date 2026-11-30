using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
//Identity ne sont pas branchés. Remplacer par les vrais services (ReportService, CreditService).
[Area("Member"), Authorize(Roles = AppRoles.User)]
public class ReportsController : Controller
{
    // Écran 17
    [HttpGet("reports")]
    public IActionResult Index(bool insufficient = false) => View(PreviewData.ReportsIndex(insufficient));

    [HttpPost("reports/generate")]
    public IActionResult Generate(GenerateReportViewModel form) =>
        RedirectToAction(nameof(Details), new { id = 3 });

    // Écran 18
    [HttpGet("reports/{id:int}")]
    public IActionResult Details(int id) => View(PreviewData.ReportDetails());

    [HttpGet("reports/{id:int}/pdf")]
    public IActionResult Download(int id) =>
        Content("Le PDF sera disponible après le branchement de QuestPDF (phase 9).");

    [HttpPost("reports/{id:int}/email")]
    public IActionResult Email(int id) => RedirectToAction(nameof(Details), new { id });
}
