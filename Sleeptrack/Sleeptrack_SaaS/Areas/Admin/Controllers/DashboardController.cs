using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Administrator")]
public class DashboardController : Controller
{
    [HttpGet("admin")]
    public IActionResult Index() => View();
}
