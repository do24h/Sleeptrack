using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize]
public class SettingsController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly AppDbContext _db;
    private readonly IStringLocalizer<SharedResource> _localizer;

    public SettingsController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AppDbContext db, IStringLocalizer<SharedResource> localizer)
    { _users = users; _signIn = signIn; _db = db; _localizer = localizer; }

    [HttpGet("settings/profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var roles = await _users.GetRolesAsync(user);
        var transactions = await _db.CreditTransactions.Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt).Select(x => (int?)x.Balance).FirstOrDefaultAsync();
        var model = new ProfileViewModel
        {
            Email = user.Email ?? "", DateOfBirth = user.DateOfBirth, Timezone = user.Timezone,
            TargetSleepHours = user.TargetSleepHours, Goal = user.Goal,
            Role = roles.FirstOrDefault() ?? "Utilisateur", CreatedAt = user.CreatedAt,
            CreditBalance = transactions ?? 0,
            SleepEntriesCount = await _db.SleepEntries.CountAsync(x => x.UserId == user.Id),
            ReportsCount = await _db.Reports.CountAsync(x => x.UserId == user.Id)
        };
        ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
        return View(model);
    }

    [HttpPost("settings/profile"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.Role));
        ModelState.Remove(nameof(model.CreatedAt));
        ModelState.Remove(nameof(model.CreditBalance));
        ModelState.Remove(nameof(model.SleepEntriesCount));
        ModelState.Remove(nameof(model.ReportsCount));
        if (model.DateOfBirth.Date >= DateTime.UtcNow.Date)
            ModelState.AddModelError(nameof(model.DateOfBirth), "La date de naissance doit être dans le passé.");
        if (!Sleeptrack_SaaS.Services.LocalizationSetup.DefaultCultures.Contains(model.Timezone, StringComparer.OrdinalIgnoreCase)
            && model.Timezone is not ("America/Toronto" or "America/Halifax" or "America/Vancouver" or "Europe/Paris" or "UTC"))
            ModelState.AddModelError(nameof(model.Timezone), "Le fuseau horaire sélectionné est invalide.");
        if (!ModelState.IsValid) return await ProfileWithErrors(model, user);
        user.DateOfBirth = model.DateOfBirth.Date;
        user.Timezone = model.Timezone;
        user.TargetSleepHours = model.TargetSleepHours;
        user.Goal = model.Goal?.Trim();
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return await ProfileWithErrors(model, user);
        }
        TempData["ProfileSaved"] = true;
        return RedirectToAction(nameof(Profile));
    }

    private async Task<IActionResult> ProfileWithErrors(ProfileViewModel model, ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        model.Email = user.Email ?? ""; model.Role = roles.FirstOrDefault() ?? "Utilisateur";
        model.CreatedAt = user.CreatedAt;
        model.CreditBalance = await _db.CreditTransactions.Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt).Select(x => (int?)x.Balance).FirstOrDefaultAsync() ?? 0;
        model.SleepEntriesCount = await _db.SleepEntries.CountAsync(x => x.UserId == user.Id);
        model.ReportsCount = await _db.Reports.CountAsync(x => x.UserId == user.Id);
        ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
        return View("Profile", model);
    }

    [HttpGet("settings/preferences")]
    public IActionResult Preferences() => View();

    [HttpGet("settings/2fa")]
    public async Task<IActionResult> TwoFactor()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (user.TwoFactorEnabled)
            return View(new EnableTwoFactorViewModel { IsEnabled = true });
        var key = await _users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            var reset = await _users.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded) return BadRequest();
            key = await _users.GetAuthenticatorKeyAsync(user);
        }
        var email = UrlEncoder.Default.Encode(user.Email ?? user.UserName ?? "Sleeptrack");
        var issuer = UrlEncoder.Default.Encode("Sleeptrack");
        return View(new EnableTwoFactorViewModel { SharedKey = key ?? "", QrCodeUri = $"otpauth://totp/{issuer}:{email}?secret={key}&issuer={issuer}&digits=6" });
    }

    [HttpPost("settings/2fa"), ValidateAntiForgeryToken]
    public async Task<IActionResult> TwoFactor(EnableTwoFactorViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var code = (model.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!ModelState.IsValid || !await _users.VerifyTwoFactorTokenAsync(user, _users.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            ModelState.AddModelError(nameof(model.Code), _localizer["TwoFactor.InvalidCode"]);
            var key = await _users.GetAuthenticatorKeyAsync(user) ?? "";
            model.SharedKey = key;
            var email = UrlEncoder.Default.Encode(user.Email ?? user.UserName ?? "Sleeptrack");
            model.QrCodeUri = $"otpauth://totp/Sleeptrack:{email}?secret={key}&issuer=Sleeptrack&digits=6";
            return View(model);
        }
        var enabled = await _users.SetTwoFactorEnabledAsync(user, true);
        if (!enabled.Succeeded)
        {
            foreach (var error in enabled.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }
        model.RecoveryCodes = (await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, 8))?.ToList() ?? [];
        return View("TwoFactorRecovery", model);
    }

    [HttpGet("settings/export")]
    public async Task<IActionResult> Export()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var id = user.Id;
        var export = new
        {
            exportedAtUtc = DateTime.UtcNow,
            account = new { user.Email, user.EmailConfirmed, user.DateOfBirth, user.Timezone, user.TargetSleepHours, user.Goal, user.CreatedAt, user.SensitiveDataConsentAt, user.MedicalDisclaimerAcknowledgedAt },
            sleepEntries = await _db.SleepEntries.AsNoTracking().Where(x => x.UserId == id).Select(x => new { x.Date, x.Bedtime, x.WakeTime, x.SleepOnsetMinutes, x.Awakenings, x.QualityRating, x.RefreshmentRating, x.Notes, x.CreatedAt }).ToListAsync(),
            habits = await _db.HabitEntries.AsNoTracking().Where(x => x.UserId == id).Select(x => new { x.Date, x.CaffeineLastTime, x.AlcoholDrinks, x.ScreenMinutesBeforeBed, x.ExerciseMinutes, x.StressLevel, x.NapMinutes, x.Notes }).ToListAsync(),
            scores = await _db.SleepScores.AsNoTracking().Where(x => x.UserId == id).Select(x => new { x.Date, x.DurationScore, x.QualityScore, x.RoutineScore, x.TotalScore, x.ComponentsJson, x.HabitScore }).ToListAsync(),
            reports = await _db.Reports.AsNoTracking().Where(x => x.UserId == id).Select(x => new { x.DateRangeStart, x.DateRangeEnd, x.ScoresJson, x.RecommendationsJson, x.CreatedAt }).ToListAsync(),
            credits = await _db.CreditTransactions.AsNoTracking().Where(x => x.UserId == id).Select(x => new { x.Type, x.Amount, x.Balance, x.CreatedAt }).ToListAsync()
        };
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", $"sleeptrack-export-{DateTime.UtcNow:yyyyMMdd}.json");
    }

    [HttpPost("settings/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(DeleteAccountViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!ModelState.IsValid || !await _users.CheckPasswordAsync(user, model.Password))
        {
            if (ModelState.IsValid) ModelState.AddModelError(nameof(model.Password), "Le mot de passe est incorrect.");
            TempData["DeleteError"] = "Confirmez la suppression et vérifiez votre mot de passe.";
            return RedirectToAction(nameof(Profile));
        }
        var result = await _users.DeleteAsync(user);
        if (!result.Succeeded)
        {
            TempData["DeleteError"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Profile));
        }
        await _signIn.SignOutAsync();
        return Redirect("/");
    }
}
