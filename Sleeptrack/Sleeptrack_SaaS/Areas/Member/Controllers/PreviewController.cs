using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

/// <summary>
/// APERÇU SEULEMENT : affiche les vues de Yumnah avec des données fictives,
/// sans base de données, sans Identity et sans le travail de Rose/Hajji.
/// À supprimer quand les vrais contrôleurs (ReportsController, CreditsController) sont branchés.
/// </summary>
[Area("Member")]
[Route("preview")]
public class PreviewController : Controller
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        ViewData["Preview"] = true;   // les vues utilisent alors _PreviewLayout
        base.OnActionExecuting(context);
    }

    [HttpGet("")]
    public IActionResult Index() => Redirect("/preview/reports");

    [HttpGet("reports")]
    public IActionResult Reports() =>
        View("~/Areas/Member/Views/Reports/Index.cshtml", PreviewData.ReportsIndex());

    [HttpGet("reports/details")]
    public IActionResult ReportDetails() =>
        View("~/Areas/Member/Views/Reports/Details.cshtml", PreviewData.ReportDetails());

    [HttpGet("reports/insufficient")]
    public IActionResult Insufficient() =>
        View("~/Areas/Member/Views/Reports/InsufficientCredits.cshtml", PreviewData.Insufficient());

    [HttpGet("credits")]
    public IActionResult Credits() =>
        View("~/Areas/Member/Views/Credits/Index.cshtml", PreviewData.Buy());

    [HttpGet("credits/success")]
    public IActionResult Success()
    {
        ViewBag.Balance = 37;
        return View("~/Areas/Member/Views/Credits/Success.cshtml", PreviewData.PaidOrder());
    }

    [HttpGet("credits/cancel")]
    public IActionResult Cancel() =>
        View("~/Areas/Member/Views/Credits/Cancel.cshtml", PreviewData.PendingOrder());

    [HttpGet("credits/checkout")]
    public IActionResult Checkout() =>
        View("~/Areas/Member/Views/Credits/FakeCheckout.cshtml", PreviewData.PendingOrder());
}
