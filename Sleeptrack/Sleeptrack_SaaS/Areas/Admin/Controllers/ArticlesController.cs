using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.

[Area("Admin"), Authorize(Roles = "Administrator")]
public class ArticlesController : Controller
{
    [HttpGet("admin/articles")]
    public IActionResult Index() => View();

    [HttpGet("admin/articles/new")]
    public IActionResult Create() => View("Form");

    [HttpGet("admin/articles/{id:int}/edit")]
    public IActionResult Edit(int id) => View("Form");
}
