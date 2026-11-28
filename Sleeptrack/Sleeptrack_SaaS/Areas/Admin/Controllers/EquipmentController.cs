using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize(Roles = "Administrator")] sur ce contrôleur.

[Area("Admin"), Authorize(Roles = "Administrator")]
public class EquipmentController : Controller
{
    [HttpGet("admin/equipment")]
    public IActionResult Index() => View();

    [HttpGet("admin/equipment/new")]
    public IActionResult Create() => View("Form");

    [HttpGet("admin/equipment/{id:int}/edit")]
    public IActionResult Edit(int id) => View("Form");
}
