using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class SleepController : Controller
{
    [HttpGet("sleep")]
    public IActionResult Index() => View();

    [HttpGet("sleep/new")]
    public IActionResult Create() => View("Form");

    [HttpGet("sleep/{id:int}/edit")]
    public IActionResult Edit(int id) => View("Form");
}
