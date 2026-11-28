using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;
[Area("Admin"), Authorize(Roles = "Administrator")]
public class UsersController : Controller
{
    [HttpGet("admin/users")]
    public IActionResult Index() => View();

    [HttpGet("admin/users/{id}/edit")]
    public IActionResult Edit(string id) => View();
}
