using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class ArticlesController : Controller
{
    [HttpGet("articles")]
    public IActionResult Index() => View();

    [HttpGet("articles/{slug}")]
    public IActionResult Details(string slug) => View();
}
