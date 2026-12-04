using System.Text.Encodings.Web;
using System.Text.Json;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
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
            Email = user.Email ?? "",
            DateOfBirth = user.DateOfBirth,
            Timezone = user.Timezone,
            TargetSleepHours = user.TargetSleepHours,
            Goal = user.Goal,
            Role = roles.FirstOrDefault() ?? "Utilisateur",
            CreatedAt = user.CreatedAt,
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
        if (!TimeZones.IsValid(model.Timezone))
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
        // The banner clock reads this preference cookie, so keep it in sync when
        // the timezone is changed from the profile page as well.
        SavePreferenceCookie("Sleeptrack.Timezone", model.Timezone);
        SavePreferenceCookie("Sleeptrack.TimezoneMode", "manual");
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
    public async Task<IActionResult> Preferences()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        if (!LocalizationSetup.TranslatedLanguages.Contains(language, StringComparer.OrdinalIgnoreCase))
            language = LocalizationSetup.DefaultUiCulture;
        return View(new PreferencesViewModel
        {
            Theme = ValidCookie("Sleeptrack.Theme", ["light", "dark", "auto"], "light"),
            Banner = ValidCookie("Sleeptrack.Banner", ["rose", "night", "dawn"], "rose"),
            ShowClock = !bool.TryParse(Request.Cookies["Sleeptrack.ShowClock"], out var showClock) || showClock,
            ClockFormat = ValidCookie("Sleeptrack.ClockFormat", ["12", "24"], "24"),
            Timezone = user.Timezone,
            UseDeviceTimezone = Request.Cookies["Sleeptrack.TimezoneMode"] == "device",
            Language = language
        });
    }

    [HttpPost("settings/preferences"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Preferences(PreferencesViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!TimeZones.IsValid(model.Timezone))
            ModelState.AddModelError(nameof(model.Timezone), _localizer["Settings.InvalidTimezone"]);
        if (!ModelState.IsValid)
        {
            ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
            return View(model);
        }

        user.Timezone = model.Timezone;
        var update = await _users.UpdateAsync(user);
        if (!update.Succeeded)
        {
            foreach (var error in update.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
            return View(model);
        }

        SavePreferenceCookie("Sleeptrack.Theme", model.Theme);
        SavePreferenceCookie("Sleeptrack.Banner", model.Banner);
        SavePreferenceCookie("Sleeptrack.ShowClock", model.ShowClock ? "true" : "false");
        SavePreferenceCookie("Sleeptrack.ClockFormat", model.ClockFormat);
        SavePreferenceCookie("Sleeptrack.Timezone", model.Timezone);
        SavePreferenceCookie("Sleeptrack.TimezoneMode", model.UseDeviceTimezone ? "device" : "manual");
        Response.Cookies.Append(LocalizationSetup.CultureCookieName,
            LocalizationSetup.CookieValue(model.Language), PreferenceCookieOptions());
        TempData["PreferencesSaved"] = true;
        return RedirectToAction(nameof(Preferences));
    }

    private string ValidCookie(string name, string[] allowed, string fallback)
    {
        var value = Request.Cookies[name];
        return value is not null && allowed.Contains(value, StringComparer.Ordinal) ? value : fallback;
    }

    private void SavePreferenceCookie(string name, string value) =>
        Response.Cookies.Append(name, value, PreferenceCookieOptions());

    private CookieOptions PreferenceCookieOptions() => new()
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1),
        IsEssential = true,
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax
    };

    [HttpPost("settings/timezone/device"), ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDeviceTimezone([FromForm] string timezone, CancellationToken ct)
    {
        if (Request.Cookies["Sleeptrack.TimezoneMode"] != "device" || !TimeZones.IsValid(timezone))
            return BadRequest();

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!string.Equals(user.Timezone, timezone, StringComparison.Ordinal))
        {
            user.Timezone = timezone;
            var result = await _users.UpdateAsync(user);
            if (!result.Succeeded) return BadRequest();
        }

        SavePreferenceCookie("Sleeptrack.Timezone", timezone);
        return NoContent();
    }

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
        string T(string fr, string en, string es) => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "en" => en,
            "es" => es,
            _ => fr
        };

        var nights = await _db.SleepEntries.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.Date).ToListAsync();
        var habits = await _db.HabitEntries.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.Date).ToListAsync();
        var scores = await _db.SleepScores.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.Date).ToListAsync();
        var reports = await _db.Reports.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.DateRangeStart).ToListAsync();
        var creditTransactions = await _db.CreditTransactions.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.CreatedAt).ToListAsync();
        var purchases = await _db.Orders.AsNoTracking().Where(x => x.UserId == id).OrderBy(x => x.CreatedAt).ToListAsync();

        string[] Row(params object?[] values) => values.Select(ExportValue).ToArray();
        var sheets = new List<AccountDataPdfSheet>
        {
            new(T("Profil", "Profile", "Perfil"), [T("Champ", "Field", "Campo"), T("Valeur", "Value", "Valor")],
            [
                Row(T("Courriel", "Email", "Correo electrónico"), user.Email),
                Row(T("Date de naissance", "Date of birth", "Fecha de nacimiento"), user.DateOfBirth),
                Row(T("Fuseau horaire", "Time zone", "Zona horaria"), user.Timezone),
                Row(T("Objectif de sommeil (heures)", "Sleep goal (hours)", "Objetivo de sueño (horas)"), user.TargetSleepHours),
                Row(T("Objectif personnel", "Personal goal", "Objetivo personal"), user.Goal),
                Row(T("Compte créé le", "Account created", "Cuenta creada"), user.CreatedAt),
                Row(T("Consentement aux données sensibles le", "Sensitive data consent date", "Fecha de consentimiento de datos sensibles"), user.SensitiveDataConsentAt),
                Row(T("Reconnaissance de l’avis médical le", "Medical disclaimer acknowledgment date", "Fecha de aceptación del aviso médico"), user.MedicalDisclaimerAcknowledgedAt)
            ]),
            new(T("Nuits", "Nights", "Noches"), [T("Date", "Date", "Fecha"), T("Coucher", "Bedtime", "Hora de acostarse"), T("Lever", "Wake time", "Hora de despertar"), T("Endormissement (minutes)", "Time to fall asleep (minutes)", "Tiempo para dormir (minutos)"), T("Réveils", "Awakenings", "Despertares"), T("Qualité (1–10)", "Quality (1–10)", "Calidad (1–10)"), T("Repos au réveil (1–10)", "Rested on waking (1–10)", "Descanso al despertar (1–10)"), T("Notes", "Notes", "Notas"), T("Saisie créée le", "Entry created", "Registro creado")],
                nights.Select(x => Row(x.Date, x.Bedtime, x.WakeTime, x.SleepOnsetMinutes, x.Awakenings, x.QualityRating, x.RefreshmentRating, x.Notes, x.CreatedAt)).ToList()),
            new(T("Habitudes", "Habits", "Hábitos"), [T("Date", "Date", "Fecha"), T("Dernière caféine", "Last caffeine", "Última cafeína"), T("Boissons alcoolisées", "Alcoholic drinks", "Bebidas alcohólicas"), T("Écrans avant le coucher (minutes)", "Screen time before bed (minutes)", "Pantallas antes de dormir (minutos)"), T("Exercice (minutes)", "Exercise (minutes)", "Ejercicio (minutos)"), T("Stress (1–10)", "Stress (1–10)", "Estrés (1–10)"), T("Sieste (minutes)", "Nap (minutes)", "Siesta (minutos)"), T("Notes", "Notes", "Notas")],
                habits.Select(x => Row(x.Date, x.CaffeineLastTime, x.AlcoholDrinks, x.ScreenMinutesBeforeBed, x.ExerciseMinutes, x.StressLevel, x.NapMinutes, x.Notes)).ToList()),
            new(T("Scores", "Scores", "Puntuaciones"), [T("Date", "Date", "Fecha"), T("Score durée", "Duration score", "Puntuación de duración"), T("Score qualité", "Quality score", "Puntuación de calidad"), T("Score régularité", "Routine score", "Puntuación de regularidad"), T("Score sommeil total", "Total sleep score", "Puntuación total de sueño"), T("Score habitudes", "Habit score", "Puntuación de hábitos")],
                scores.Select(x => Row(x.Date, x.DurationScore, x.QualityScore, x.RoutineScore, x.TotalScore, x.HabitScore)).ToList()),
            new(T("Rapports", "Reports", "Informes"), [T("Début de période", "Period start", "Inicio del período"), T("Fin de période", "Period end", "Fin del período"), T("Créé le", "Created", "Creado el"), T("Nombre de jours", "Number of days", "Número de días"), T("Score moyen", "Average score", "Puntuación media"), T("Meilleur score", "Best score", "Mejor puntuación"), T("Date du meilleur score", "Best score date", "Fecha de mejor puntuación"), T("Score le plus bas", "Lowest score", "Puntuación más baja"), T("Date du score le plus bas", "Lowest score date", "Fecha de puntuación más baja"), T("Évolution", "Trend", "Tendencia")],
                reports.Select(x =>
                {
                    var data = ReportJson.ReadData(x.ScoresJson);
                    return Row(x.DateRangeStart, x.DateRangeEnd, x.CreatedAt, data.DaysCount, data.AvgTotal, data.BestTotal, data.BestDate, data.WorstTotal, data.WorstDate, data.TrendDelta);
                }).ToList()),
            new(T("Recommandations", "Recommendations", "Recomendaciones"), [T("Début de période", "Period start", "Inicio del período"), T("Fin de période", "Period end", "Fin del período"), T("Recommandation", "Recommendation", "Recomendación")],
                reports.SelectMany(x => ReportJson.ReadRecommendations(x.RecommendationsJson).Select(r => Row(x.DateRangeStart, x.DateRangeEnd, DisplayHelpers.Advice(_localizer, r)))).ToList()),
            new(T("Crédits", "Credits", "Créditos"), [T("Type", "Type", "Tipo"), T("Variation de crédits", "Credit change", "Cambio de créditos"), T("Solde après transaction", "Balance after transaction", "Saldo después de la transacción"), T("Date", "Date", "Fecha")],
                creditTransactions.Select(x => Row(x.Type, x.Amount, x.Balance, x.CreatedAt)).ToList()),
            new(T("Achats", "Purchases", "Compras"), [T("Montant", "Amount", "Importe"), T("Devise", "Currency", "Moneda"), T("État", "Status", "Estado"), T("Crédits accordés", "Credits granted", "Créditos concedidos"), T("Date", "Date", "Fecha")],
                purchases.Select(x => Row(x.Amount, x.Currency, x.Status, x.CreditsGranted, x.CreatedAt)).ToList())
        };

        var averageScore = scores.Count == 0 ? T("Aucune donnée", "No data", "Sin datos") : scores.Average(x => x.TotalScore).ToString("0.0", CultureInfo.CurrentCulture) + "/100";
        var overview = new AccountDataPdfOverview(
            T("Vos données de sommeil", "Your sleep data", "Tus datos de sueño"),
            T("Un aperçu clair de vos informations Sleeptrack", "A clear overview of your Sleeptrack information", "Un resumen claro de tu información de Sleeptrack"),
            T("Ce document rassemble les informations associées à votre compte, classées par section.", "This document gathers the information associated with your account, organized by section.", "Este documento reúne la información asociada a tu cuenta, organizada por sección."),
            T("Document créé le", "Document created", "Documento creado el"),
            T("Nuits enregistrées", "Nights logged", "Noches registradas"),
            T("Score moyen", "Average score", "Puntuación media"),
            T("Jours d’habitudes", "Habit days", "Días de hábitos"),
            T("Rapports", "Reports", "Informes"),
            T("Dans ce document", "In this document", "En este documento"),
            T("Vos données sont personnelles. Conservez ce document dans un endroit sûr. Les scores sont informatifs et ne constituent pas un diagnostic médical.", "Your data is personal. Keep this document somewhere safe. Scores are informational and are not a medical diagnosis.", "Tus datos son personales. Guarda este documento en un lugar seguro. Las puntuaciones son informativas y no constituyen un diagnóstico médico."),
            T("Export personnel Sleeptrack - Données confidentielles", "Personal Sleeptrack export - Confidential data", "Exportación personal de Sleeptrack - Datos confidenciales"),
            T("Page", "Page", "Página"),
            nights.Count.ToString(CultureInfo.CurrentCulture),
            averageScore,
            habits.Count.ToString(CultureInfo.CurrentCulture),
            reports.Count.ToString(CultureInfo.CurrentCulture),
            DateTime.Now);
        var pdf = AccountDataPdfExporter.Generate(overview, sheets);
        return File(pdf, "application/pdf", $"sleeptrack-data-{DateTime.UtcNow:yyyyMMdd}.pdf");
    }

    private static string ExportValue(object? value)
    {
        return value switch
        {
            null => string.Empty,
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            DateOnly dateOnly => dateOnly.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            TimeSpan time => time.ToString("hh\\:mm", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
            _ => value.ToString() ?? string.Empty
        };
    }

    [HttpPost("settings/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(DeleteAccountViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!ModelState.IsValid || !await _users.CheckPasswordAsync(user, model.Password))
        {
            if (ModelState.IsValid) ModelState.AddModelError(nameof(model.Password), "Le mot de passe est incorrect.");
            TempData["DeleteError"] = _localizer["Settings.DeleteCheckError"].Value;
            return RedirectToAction(nameof(Preferences));
        }
        var result = await _users.DeleteAsync(user);
        if (!result.Succeeded)
        {
            TempData["DeleteError"] = string.Join(" ", result.Errors.Select(e => e.Description));
            return RedirectToAction(nameof(Preferences));
        }
        await _signIn.SignOutAsync();
        return Redirect("/");
    }
}
