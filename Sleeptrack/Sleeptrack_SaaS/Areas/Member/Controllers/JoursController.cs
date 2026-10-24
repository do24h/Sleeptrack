using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class JoursController : Controller
{
    [HttpGet("jours")]
    public IActionResult Index() => View();

    [HttpGet("jours/nouvelle")]
    public IActionResult Create() => View("Form");

    [HttpGet("jours/{id:int}/modifier")]
    public IActionResult Edit(int id) => View("Form");
}
