using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    // ---------------- US-44 ----------------
    //
    // Les trois écrans affichaient des commandes fabriquées dans PreviewData : rien
    // n'était enregistré, et le solde ne bougeait pas. La commande est maintenant
    // créée en base avant le paiement, puis confirmée ou annulée.
    //
    // Le paiement lui-même reste simulé — c'est l'US-43. Quand Stripe arrivera,
    // seule la redirection ci-dessous change : au lieu d'aller vers FakeCheckout,
    // Checkout ouvrira la session Stripe avec l'identifiant de cette commande, et
    // le retour de Stripe appellera ConfirmPurchaseAsync, exactement comme FakePay.

    [HttpPost("credits/checkout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(CancellationToken ct)
    {
        var order = await credits.StartPurchaseAsync(UserId, ct);
        return RedirectToAction(nameof(FakeCheckout), new { id = order.Id });
    }

    [HttpGet("credits/checkout/{id:int}")]
    public async Task<IActionResult> FakeCheckout(int id, CancellationToken ct)
    {
        // GetOrderAsync filtre sur l'utilisateur : un membre qui devine le numéro
        // d'une commande voisine obtient un 404, pas la commande de quelqu'un d'autre.
        var order = await credits.GetOrderAsync(UserId, id, ct);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost("credits/{id:int}/pay"), ValidateAntiForgeryToken]
    public async Task<IActionResult> FakePay(int id, CancellationToken ct)
    {
        var order = await credits.ConfirmPurchaseAsync(UserId, id, ct: ct);
        return order is null ? NotFound() : RedirectToAction(nameof(Success), new { id = order.Id });
    }

    [HttpPost("credits/{id:int}/cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id, CancellationToken ct)
    {
        var order = await credits.CancelPurchaseAsync(UserId, id, ct);
        return order is null ? NotFound() : RedirectToAction(nameof(Cancel), new { id = order.Id });
    }

    // Écran 20
    [HttpGet("credits/success/{id:int}")]
    public async Task<IActionResult> Success(int id, CancellationToken ct)
    {
        var order = await credits.GetOrderAsync(UserId, id, ct);
        if (order is null) return NotFound();

        ViewBag.Balance = await credits.GetBalanceAsync(UserId, ct);
        return View(order);
    }

    // Écran 21
    [HttpGet("credits/cancel/{id:int}")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct)
    {
        var order = await credits.GetOrderAsync(UserId, id, ct);
        if (order is null) return NotFound();

        ViewBag.Balance = await credits.GetBalanceAsync(UserId, ct);
        return View(order);
    }
}
