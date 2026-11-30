using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
public class CreditsController : Controller
{
    // Écran 19
    [HttpGet("credits")]
    public IActionResult Index() => View(PreviewData.Buy());

    [HttpPost("credits/checkout")]
    public IActionResult Checkout() => RedirectToAction(nameof(FakeCheckout));

    // Page de paiement simulée
    [HttpGet("credits/checkout")]
    public IActionResult FakeCheckout() => View(PreviewData.PendingOrder());

    [HttpPost("credits/pay")]
    public IActionResult FakePay() => RedirectToAction(nameof(Success));

    // Écran 20
    [HttpGet("credits/success")]
    public IActionResult Success()
    {
        ViewBag.Balance = 40;
        return View(PreviewData.PaidOrder());
    }

    // Écran 21
    [HttpGet("credits/cancel")]
    public IActionResult Cancel()
    {
        ViewBag.Balance = 10;
        return View(PreviewData.CanceledOrder());
    }
}
