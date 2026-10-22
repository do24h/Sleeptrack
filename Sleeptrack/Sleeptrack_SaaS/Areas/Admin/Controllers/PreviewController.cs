using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

/// <summary>APERÇU SEULEMENT (voir Member/PreviewController). À supprimer à l intégration.</summary>
[Area("Admin")]
[Route("admin/preview")]
public class PreviewController : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData["Preview"] = true;
        base.OnActionExecuting(context);
    }

    [HttpGet("")]
    public IActionResult Index() => Redirect("/admin/preview/reports");

    [HttpGet("reports")]
    public IActionResult Reports() =>
        View("~/Areas/Admin/Views/Reports/Index.cshtml", PreviewData.AdminReports());

    [HttpGet("credits")]
    public IActionResult Credits(string tab = "transactions") =>
        View("~/Areas/Admin/Views/Credits/Index.cshtml", PreviewData.AdminCredits(tab));
}
