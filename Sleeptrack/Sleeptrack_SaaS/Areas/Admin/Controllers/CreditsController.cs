using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class CreditsController : Controller
{
    // Écran 24
    [HttpGet("admin/credits")]
    public IActionResult Index() => View(PreviewData.AdminCredits());
}
