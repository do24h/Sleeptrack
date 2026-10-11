using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.

[Area("Admin")]
public class UsersController : Controller
{
    [HttpGet("admin/users")]
    public IActionResult Index() => View();

    [HttpGet("admin/users/{id}/edit")]
    public IActionResult Edit(string id) => View();
}
