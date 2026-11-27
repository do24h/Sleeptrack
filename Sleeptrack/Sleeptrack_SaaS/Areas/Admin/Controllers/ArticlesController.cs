using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class ArticlesController : Controller
{
    [HttpGet("admin/articles")]
    public IActionResult Index() => View();

    [HttpGet("admin/articles/new")]
    public IActionResult Create() => View("Form");

    [HttpGet("admin/articles/{id:int}/edit")]
    public IActionResult Edit(int id) => View("Form");
}
