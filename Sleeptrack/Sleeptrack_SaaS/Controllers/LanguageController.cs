using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Controllers;

/// US-54 — mémorise la langue choisie dans un cookie de culture.
public class LanguageController : Controller
{
    [HttpGet("langue/{culture}")]
    [HttpGet("langue")]    
    public IActionResult Set(string culture, string? returnUrl = null)
    {
        if (LocalizationSetup.IsSupported(culture))
        {
            Response.Cookies.Append(
                LocalizationSetup.CultureCookieName,
                LocalizationSetup.CookieValue(culture),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = false,
                    SameSite = SameSiteMode.Lax
                });
        }
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
