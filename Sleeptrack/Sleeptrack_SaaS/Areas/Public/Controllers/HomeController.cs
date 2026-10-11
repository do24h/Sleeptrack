using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class HomeController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpGet("error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("~/Views/Shared/Error.cshtml", new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
}
