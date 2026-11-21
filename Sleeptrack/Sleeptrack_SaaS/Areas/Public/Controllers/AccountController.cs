using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;

    public AccountController(UserManager<ApplicationUser> userManager,
                             SignInManager<ApplicationUser> signInManager,
                             AppDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet("login")]
    public IActionResult Login() => View();

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/dashboard");

        if (result.RequiresTwoFactor)
            return RedirectToAction("Login", "TwoFactor", new { rememberMe = model.RememberMe });

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Compte verrouillé temporairement. Réessayez plus tard."
            : "Courriel ou mot de passe invalide.");
        return View(model);
    }

    [HttpGet("register")]
    public IActionResult Register() => View();

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            DateOfBirth = model.DateOfBirth,
            Timezone = model.Timezone,
            TargetSleepHours = model.TargetSleepHours,
            Goal = model.Goal
        };

        // Tout ou rien : le compte et les 10 crédits gratuits sont créés ensemble.
        await using var tx = await _db.Database.BeginTransactionAsync();

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "User");

        _db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = user.Id,
            Type = CreditTransactionType.FreeGrant,
            Amount = 10,
            Balance = 10
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        await _signInManager.SignInAsync(user, isPersistent: false);
        return Redirect("/dashboard");   // plus tard : /confirm-email
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Redirect("/");
    }

    [HttpGet("forgot-password")]
    public IActionResult ForgotPassword() => View();

    [HttpGet("reset-password")]
    public IActionResult ResetPassword() => View();

    [HttpGet("confirm-email")]
    public IActionResult ConfirmEmail() => View();
}
