using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class UsersController : Controller
{
    [HttpGet("admin/users")]
    public IActionResult Index() => View();

    [HttpGet("admin/users/{id}/edit")]
    public IActionResult Edit(string id) => View();
}
