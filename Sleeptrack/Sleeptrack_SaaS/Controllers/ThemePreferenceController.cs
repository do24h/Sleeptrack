using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Sleeptrack_SaaS.Controllers;

[AllowAnonymous]
public sealed class ThemePreferenceController : Controller
{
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
