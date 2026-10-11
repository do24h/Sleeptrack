using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
// TODO Phase 3 (Identity) : ajouter [Authorize] sur ce contrôleur.

[Area("Member")]
public class ReportsController : Controller
{
    [HttpGet("reports")]
    public IActionResult Index() => View();

    [HttpGet("reports/{id:int}")]
    public IActionResult Details(int id) => View();
}
