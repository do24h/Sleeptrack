using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class NuitsController : Controller
{
    [HttpGet("nuits")]
    public IActionResult Index() => View();

    [HttpGet("nuits/nouvelle")]
    public IActionResult Create() => View("Form");

    [HttpGet("nuits/{id:int}/modifier")]
    public IActionResult Edit(int id) => View("Form");
}
