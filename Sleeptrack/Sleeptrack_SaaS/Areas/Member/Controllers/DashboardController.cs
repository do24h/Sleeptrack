using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;
[Area("Member"), Authorize]
public class DashboardController : Controller
{
    [HttpGet("tableau-de-bord")]
    public IActionResult Index() => View();
}
