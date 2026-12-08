using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class TwoFactorController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    public TwoFactorController(SignInManager<ApplicationUser> signInManager) => _signInManager = signInManager;

    [HttpGet("2fa/login")]
    public IActionResult Login(bool rememberMe = false, string? returnUrl = null) =>
        View(new VerifyTwoFactorViewModel
        {
            RememberMe = rememberMe,
            ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null
        });

    [HttpPost("2fa/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(VerifyTwoFactorViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = string.IsNullOrWhiteSpace(model.RecoveryCode)
            ? await _signInManager.TwoFactorAuthenticatorSignInAsync(model.Code, model.RememberMe, model.RememberMachine)
            : await _signInManager.TwoFactorRecoveryCodeSignInAsync(model.RecoveryCode);
        if (result.Succeeded) return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : "/tableau-de-bord");
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Compte temporairement verrouillé. Réessayez plus tard."
            : "Le code est invalide ou expiré.");
        return View(model);
    }
}
