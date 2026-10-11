using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class HabitsController : Controller
{
    [HttpGet("habits")]
    public IActionResult Index() => View();

    [HttpGet("habits/new")]
    public IActionResult Create() => View("Form");

    [HttpGet("habits/{id:int}/edit")]
    public IActionResult Edit(int id) => View("Form");
}
