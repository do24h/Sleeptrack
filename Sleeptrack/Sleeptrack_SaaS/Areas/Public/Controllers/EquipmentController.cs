using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class EquipmentController : Controller
{
    [HttpGet("equipment")]
    public IActionResult Index() => View();
}
