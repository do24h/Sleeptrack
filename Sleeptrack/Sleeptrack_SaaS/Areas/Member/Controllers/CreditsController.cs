using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
public class CreditsController(ICreditService credits) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Écran 19 — US-42 : solde et historique réels.
    [HttpGet("credits")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await credits.GetMemberPageAsync(UserId, ct));

    // Le paiement lui-même est l'US-43 (phase 9) : ces écrans restent simulés.
    [HttpPost("credits/checkout")]
    public IActionResult Checkout() => RedirectToAction(nameof(FakeCheckout));

    [HttpGet("credits/checkout")]
    public IActionResult FakeCheckout() => View(PreviewData.PendingOrder());

    [HttpPost("credits/pay")]
    public IActionResult FakePay() => RedirectToAction(nameof(Success));

    // Écran 20
    [HttpGet("credits/success")]
    public async Task<IActionResult> Success(CancellationToken ct)
    {
        ViewBag.Balance = await credits.GetBalanceAsync(UserId, ct);
        return View(PreviewData.PaidOrder());
    }

    // Écran 21
    [HttpGet("credits/cancel")]
    public async Task<IActionResult> Cancel(CancellationToken ct)
    {
        ViewBag.Balance = await credits.GetBalanceAsync(UserId, ct);
        return View(PreviewData.CanceledOrder());
    }
}
