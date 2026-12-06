using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;
using System.Security.Cryptography;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly AppDbContext _db;
    private readonly IStringLocalizer<SharedResource> _localizer;
    private readonly IAccountEmailSender _emailSender;
    private readonly ILogger<AccountController> _logger;
    private readonly IWebHostEnvironment _environment;

    public AccountController(UserManager<ApplicationUser> userManager,
                             SignInManager<ApplicationUser> signInManager,
                             AppDbContext db,
                             IStringLocalizer<SharedResource> localizer,
                             IAccountEmailSender emailSender,
                             ILogger<AccountController> logger,
                             IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
        _localizer = localizer;
        _emailSender = emailSender;
        _logger = logger;
        _environment = environment;
    }

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        return View();
    }

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
        if (!ModelState.IsValid) return View(model);

        var account = await _userManager.FindByEmailAsync(model.Email);
        var defaultDestination = account is not null && await _userManager.IsInRoleAsync(account, AppRoles.Administrator)
            ? "/admin"
            : "/tableau-de-bord";
        var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : defaultDestination;

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
            return LocalRedirect(destination);

        if (result.RequiresTwoFactor)
            return RedirectToAction("Login", "TwoFactor", new { rememberMe = model.RememberMe, returnUrl = destination });

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? _localizer["Account.LoginLocked"]
            : _localizer["Account.LoginInvalid"]);
        return View(model);
    }

    [HttpGet("access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [HttpGet("register")]
    public IActionResult Register() => View(new RegisterViewModel
    {
        Timezone = "America/Toronto",
        TargetSleepHours = 8
    });

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!model.ConsentData)
            ModelState.AddModelError(nameof(model.ConsentData), _localizer["Register.ConsentRequired"]);

        if (!model.AcknowledgeNotMedical)
            ModelState.AddModelError(nameof(model.AcknowledgeNotMedical), _localizer["Register.MedicalNoticeRequired"]);

        if (!ModelState.IsValid) return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            DateOfBirth = model.DateOfBirth!.Value,
            Timezone = model.Timezone,
            TargetSleepHours = model.TargetSleepHours!.Value,
            Goal = model.Goal,
            SensitiveDataConsentAt = DateTime.UtcNow,
            MedicalDisclaimerAcknowledgedAt = DateTime.UtcNow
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

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        if (!roleResult.Succeeded)
        {
            ModelState.AddModelError(string.Empty, _localizer["Account.RoleAssignmentFailed"]);
            return View(model);
        }

        _db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = user.Id,
            Type = CreditTransactionType.FreeGrant,
            Amount = 10,
            Balance = 10
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        try
        {
            await SendConfirmationEmailAsync(user);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to send an account confirmation email.");
            TempData["ConfirmationEmailError"] = true;
        }
        return RedirectToAction(nameof(ConfirmEmail), new { email = user.Email });
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return Redirect("/");
    }

    [HttpGet("forgot-password")]
    public IActionResult ForgotPassword(string? email = null) => View(new ForgotPasswordViewModel { Email = email ?? string.Empty });

    [HttpPost("forgot-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is not null && await _userManager.IsEmailConfirmedAsync(user))
        {
            var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            user.PasswordResetCodeHash = _userManager.PasswordHasher.HashPassword(user, code);
            user.PasswordResetCodeExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);
            user.PasswordResetCodeAttempts = 0;
            var update = await _userManager.UpdateAsync(user);
            if (update.Succeeded)
            {
                try
                {
                    await _emailSender.SendCodeAsync(user.Email!, _localizer["Password.ResetEmailSubject"], code);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Failed to send a password reset code.");
                    user.PasswordResetCodeHash = null;
                    user.PasswordResetCodeExpiresAtUtc = null;
                    user.PasswordResetCodeAttempts = 0;
                    await _userManager.UpdateAsync(user);
                    if (_environment.IsDevelopment()) TempData["PasswordResetEmailError"] = true;
                    return RedirectToAction(nameof(ForgotPassword), new { email = model.Email });
                }
            }
            else
            {
                _logger.LogError("Could not save a password reset request for the account.");
                if (_environment.IsDevelopment()) TempData["PasswordResetEmailError"] = true;
                return RedirectToAction(nameof(ForgotPassword), new { email = model.Email });
            }
        }
        TempData["ResetCodeRequested"] = true; // Réponse identique pour éviter de révéler l'existence d'un compte.
        return RedirectToAction(nameof(ResetPassword), new { email = model.Email });
    }

    [HttpGet("reset-password")]
    public IActionResult ResetPassword(string? email, string? code) =>
        View(new ResetPasswordViewModel { Email = email ?? string.Empty, Code = code ?? string.Empty });

    [HttpPost("reset-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is null || !user.EmailConfirmed || user.PasswordResetCodeHash is null
            || user.PasswordResetCodeExpiresAtUtc <= DateTime.UtcNow || user.PasswordResetCodeAttempts >= 5)
        {
            ModelState.AddModelError(string.Empty, _localizer["Password.InvalidLink"]);
            return View(model);
        }

        var verification = _userManager.PasswordHasher.VerifyHashedPassword(user, user.PasswordResetCodeHash, model.Code);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.PasswordResetCodeAttempts++;
            await _userManager.UpdateAsync(user);
            ModelState.AddModelError(nameof(model.Code), _localizer["Password.InvalidCode"]);
            return View(model);
        }

        foreach (var validator in _userManager.PasswordValidators)
        {
            var validation = await validator.ValidateAsync(_userManager, user, model.Password);
            if (!validation.Succeeded)
            {
                foreach (var error in validation.Errors) ModelState.AddModelError(nameof(model.Password), error.Description);
                return View(model);
            }
        }

        // Le code est consommé avant le changement de mot de passe pour empêcher sa réutilisation.
        user.PasswordResetCodeHash = null;
        user.PasswordResetCodeExpiresAtUtc = null;
        user.PasswordResetCodeAttempts = 0;
        var cleared = await _userManager.UpdateAsync(user);
        if (!cleared.Succeeded)
        {
            ModelState.AddModelError(string.Empty, _localizer["Password.InvalidCode"]);
            return View(model);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.Password);
        if (result.Succeeded)
        {
            TempData["PasswordReset"] = true;
            return RedirectToAction(nameof(Login));
        }
        foreach (var error in result.Errors)
            {
                var field = error.Code switch
                {
                    nameof(IdentityErrorDescriber.InvalidEmail) or
                    nameof(IdentityErrorDescriber.InvalidUserName) or
                    nameof(IdentityErrorDescriber.DuplicateEmail) or
                    nameof(IdentityErrorDescriber.DuplicateUserName) => nameof(model.Email),
                    nameof(IdentityErrorDescriber.PasswordTooShort) or
                    nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) or
                    nameof(IdentityErrorDescriber.PasswordRequiresDigit) or
                    nameof(IdentityErrorDescriber.PasswordRequiresLower) or
                    nameof(IdentityErrorDescriber.PasswordRequiresUpper) or
                    nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => nameof(model.Password),
                    _ => string.Empty
                };

                ModelState.AddModelError(field, error.Description);
            }
        return View(model);
    }

    [HttpGet("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code, string? email)
    {
        if (userId is not null && code is not null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null)
            {
                var result = await _userManager.ConfirmEmailAsync(user, code);
                ViewData["Confirmed"] = result.Succeeded;
                ViewData["Email"] = user.Email;
                return View();
            }
        }
        ViewData["Email"] = email;
        return View();
    }

    [HttpPost("confirm-email")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmEmail(string email)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is not null && !await _userManager.IsEmailConfirmedAsync(user))
        {
            try
            {
                await SendConfirmationEmailAsync(user);
                ViewData["Sent"] = true;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to resend an account confirmation email.");
                ViewData["SendFailed"] = true;
            }
        }
        ViewData["Email"] = email;
        return View();
    }

    private async Task SendConfirmationEmailAsync(ApplicationUser user)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = Url.Action(nameof(ConfirmEmail), "Account", new
        {
            area = "Public", userId = user.Id, code = token, email = user.Email
        }, Request.Scheme)!;
        await _emailSender.SendAsync(user.Email!, "Confirmation du courriel Sleeptrack", link);
    }
}
