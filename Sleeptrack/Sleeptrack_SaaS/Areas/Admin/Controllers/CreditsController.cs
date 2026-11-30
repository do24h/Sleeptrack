using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public class CreditsController(ICreditService credits) : Controller
{
    // Écran 24 — US-53 : transactions et commandes réelles.
    [HttpGet("admin/credits")]
    public async Task<IActionResult> Index(CancellationToken ct, int page = 1) =>
        View(await credits.GetAdminPageAsync(page, ct));
}
