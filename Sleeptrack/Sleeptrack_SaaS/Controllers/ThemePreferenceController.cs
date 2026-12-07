using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Controllers;

[AllowAnonymous]
public sealed class ThemePreferenceController : Controller
{
    [HttpGet("/preferences/theme")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Read()
    {
        var theme = Request.Cookies["Sleeptrack.Theme"];
        if (theme is not ("light" or "dark" or "auto"))
            theme = "light";

        return Json(new { theme });
    }

    [HttpPost("/preferences/theme")]
    [ValidateAntiForgeryToken]
    public IActionResult Save(string theme)
    {
        if (theme is not ("light" or "dark" or "auto"))
            return BadRequest();

        Response.Cookies.Append("Sleeptrack.Theme", theme, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        return NoContent();
    }
}
