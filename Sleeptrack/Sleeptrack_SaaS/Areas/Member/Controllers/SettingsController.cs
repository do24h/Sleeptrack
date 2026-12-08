using System.Text.Encodings.Web;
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
        var transactions = await _db.CreditTransactions.Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt).Select(x => (int?)x.Balance).FirstOrDefaultAsync();
        var model = new ProfileViewModel
        {
            Email = user.Email ?? "",
            Name = Request.Cookies[UserPreferenceCookieNames.DisplayName(user.Id)],
            DateOfBirth = user.DateOfBirth,
            TargetSleepHours = user.TargetSleepHours,
            Goal = user.Goal,
            CreatedAt = user.CreatedAt,
            CreditBalance = transactions ?? 0
        };
        return View(model);
    }

    [HttpPost("settings/profile"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        ModelState.Remove(nameof(model.Email));
        ModelState.Remove(nameof(model.CreatedAt));
        ModelState.Remove(nameof(model.CreditBalance));
        if (model.DateOfBirth.Date >= DateTime.UtcNow.Date)
            ModelState.AddModelError(nameof(model.DateOfBirth), "La date de naissance doit être dans le passé.");
        if (!ModelState.IsValid) return await ProfileWithErrors(model, user);
        user.DateOfBirth = model.DateOfBirth.Date;
        user.TargetSleepHours = model.TargetSleepHours;
        user.Goal = model.Goal?.Trim();
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return await ProfileWithErrors(model, user);
        }
        var displayName = model.Name?.Trim();
        var displayNameCookie = UserPreferenceCookieNames.DisplayName(user.Id);
        if (string.IsNullOrWhiteSpace(displayName))
            Response.Cookies.Delete(displayNameCookie, PreferenceCookieOptions());
        else
            SavePreferenceCookie(displayNameCookie, displayName);
        TempData["ProfileSaved"] = true;
        return RedirectToAction(nameof(Profile));
    }

    private async Task<IActionResult> ProfileWithErrors(ProfileViewModel model, ApplicationUser user)
    {
        model.Email = user.Email ?? "";
        model.CreatedAt = user.CreatedAt;
        model.CreditBalance = await _db.CreditTransactions.Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt).Select(x => (int?)x.Balance).FirstOrDefaultAsync() ?? 0;
        return View("Profile", model);
    }

    [HttpGet("settings/preferences")]
    public async Task<IActionResult> Preferences()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        ViewData["TwoFactorEnabled"] = user.TwoFactorEnabled;
        // On raisonne en CULTURE et non plus en langue : « en-CA » et « en-US » sont
        // deux choix distincts, et c'est la culture qui décide de la devise.
        var language = CultureInfo.CurrentUICulture.Name;
        if (!LocalizationSetup.SelectableCultures.Contains(language, StringComparer.OrdinalIgnoreCase))
            language = LocalizationSetup.DefaultCulture;
        return View(new PreferencesViewModel
        {
            Theme = ValidCookie("Sleeptrack.Theme", ["light", "dark", "auto"], "light"),
            Banner = ValidCookie("Sleeptrack.Banner", ["rose", "night", "dawn"], "rose"),
            ClockColor = ValidCookie("Sleeptrack.ClockColor", ["match", "rose", "night", "dawn"], "match"),
            ShowClock = !bool.TryParse(Request.Cookies["Sleeptrack.ShowClock"], out var showClock) || showClock,
            ClockFormat = ValidCookie("Sleeptrack.ClockFormat", ["12", "24"], "24"),
            Timezone = user.Timezone,
            UseDeviceTimezone = Request.Cookies["Sleeptrack.TimezoneMode"] == "device",
            Language = language,
            // US-42 — « auto » tant que rien n'a été choisi : la devise suit la langue.
            Currency = Currencies.ChosenCode
        });
    }

    [HttpPost("settings/preferences"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Preferences(PreferencesViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!TimeZones.IsValid(model.Timezone))
            ModelState.AddModelError(nameof(model.Timezone), _localizer["Settings.InvalidTimezone"]);

        if (!LocalizationSetup.SelectableCultures.Contains(model.Language, StringComparer.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Language), _localizer["Settings.InvalidLanguage"]);

        // US-42 — « auto » signifie « suivre la langue » ; sinon le code doit figurer
        // au catalogue des devises.
        if (model.Currency != Currencies.FollowLanguage && !Currencies.IsSelectable(model.Currency))
            ModelState.AddModelError(nameof(model.Currency), _localizer["Settings.InvalidCurrency"]);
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
        SavePreferenceCookie("Sleeptrack.ClockColor", model.ClockColor);
        SavePreferenceCookie("Sleeptrack.ShowClock", model.ShowClock ? "true" : "false");
        SavePreferenceCookie("Sleeptrack.ClockFormat", model.ClockFormat);
        SavePreferenceCookie("Sleeptrack.Timezone", model.Timezone);
        SavePreferenceCookie("Sleeptrack.TimezoneMode", model.UseDeviceTimezone ? "device" : "manual");
        Response.Cookies.Append(LocalizationSetup.CultureCookieName,
            LocalizationSetup.CookieValue(model.Language), PreferenceCookieOptions());

        // « auto » n'est pas un code de devise : on efface le cookie plutôt que d'y
        // écrire une valeur que Currencies devrait ensuite apprendre à ignorer.
        if (model.Currency == Currencies.FollowLanguage)
            Response.Cookies.Delete(Currencies.CookieName);
        else
            SavePreferenceCookie(Currencies.CookieName, model.Currency.ToUpperInvariant());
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
        SameSite = SameSiteMode.Lax,
        Path = "/"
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
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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
            await _signIn.RefreshSignInAsync(user);
            key = await _users.GetAuthenticatorKeyAsync(user);
        }
        return TwoFactorSetup(user, key);
    }

    [HttpPost("settings/2fa"), ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TwoFactor(EnableTwoFactorViewModel model)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();
        var code = (model.Code ?? "").Replace(" ", "").Replace("-", "");
        if (!ModelState.IsValid || !await _users.VerifyTwoFactorTokenAsync(user, _users.Options.Tokens.AuthenticatorTokenProvider, code))
        {
            ModelState.AddModelError(nameof(model.Code), _localizer["TwoFactor.InvalidCode"]);
            return TwoFactorSetup(user, await _users.GetAuthenticatorKeyAsync(user));
        }
        var enabled = await _users.SetTwoFactorEnabledAsync(user, true);
        if (!enabled.Succeeded)
        {
            foreach (var error in enabled.Errors) ModelState.AddModelError(string.Empty, error.Description);
            return TwoFactorSetup(user, await _users.GetAuthenticatorKeyAsync(user));
        }
        model.RecoveryCodes = (await _users.GenerateNewTwoFactorRecoveryCodesAsync(user, 8))?.ToList() ?? [];
        await _signIn.RefreshSignInAsync(user);
        return View("TwoFactorRecovery", model);
    }

    private IActionResult TwoFactorSetup(ApplicationUser user, string? key)
    {
        var email = UrlEncoder.Default.Encode(user.Email ?? user.UserName ?? "Sleeptrack");
        return View(nameof(TwoFactor), new EnableTwoFactorViewModel
        {
            SharedKey = key ?? "",
            QrCodeUri = string.IsNullOrWhiteSpace(key) ? ""
                : $"otpauth://totp/Sleeptrack:{email}?secret={key}&issuer=Sleeptrack&digits=6"
        });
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
            new(T("Historique des crédits", "Credit history", "Historial de créditos"), [T("Opération", "Operation", "Operación"), T("Variation de crédits", "Credit change", "Cambio de créditos"), T("Solde après transaction", "Balance after transaction", "Saldo después de la transacción"), T("Date", "Date", "Fecha")],
                creditTransactions.Select(x => Row(x.Type switch
                {
                    CreditTransactionType.FreeGrant => T("Crédits offerts", "Free credits", "Créditos gratuitos"),
                    CreditTransactionType.Purchase => T("Achat de crédits", "Credit purchase", "Compra de créditos"),
                    _ => T("Rapport premium", "Premium report", "Informe premium")
                }, x.Amount, x.Balance, x.CreatedAt)).ToList()),
            new(T("Achats", "Purchases", "Compras"), [T("Montant", "Amount", "Importe"), T("Devise", "Currency", "Moneda"), T("État", "Status", "Estado"), T("Crédits accordés", "Credits granted", "Créditos concedidos"), T("Date", "Date", "Fecha")],
                purchases.Select(x => Row(x.Amount, x.Currency, x.Status, x.CreditsGranted, x.CreatedAt)).ToList())
        };
        sheets = sheets.Select(sheet => sheet with
        {
            EmptyMessage = T("Aucune donnée enregistrée.", "No data recorded.", "No hay datos registrados.")
        }).ToList();

        var overview = new AccountDataPdfOverview(
            T("Copie de vos données Sleeptrack", "Copy of your Sleeptrack data", "Copia de tus datos de Sleeptrack"),
            T("Export de vos données personnelles", "Personal data export", "Exportación de tus datos personales"),
            T("Ce PDF contient vos données enregistrées dans Sleeptrack. Il ne génère pas de rapport premium et ne débite aucun crédit.", "This PDF contains the data you recorded in Sleeptrack. It does not generate a premium report or use credits.", "Este PDF contiene los datos que registraste en Sleeptrack. No genera un informe premium ni consume créditos."),
            T("Document créé le", "Document created", "Documento creado el"),
            T("Nuits enregistrées", "Nights logged", "Noches registradas"),
            T("Jours d’habitudes", "Habit days", "Días de hábitos"),
            T("Scores enregistrés", "Recorded scores", "Puntuaciones registradas"),
            T("Données incluses", "Included data", "Datos incluidos"),
            T("Cet export est gratuit et ne débite aucun crédit. L’historique des crédits liste des opérations antérieures. Conservez ce document en lieu sûr. Les scores ne constituent pas un diagnostic médical.", "This export is free and does not use credits. Credit history lists past transactions. Keep this document somewhere safe. Scores are not a medical diagnosis.", "Esta exportación es gratuita y no consume créditos. El historial de créditos muestra operaciones anteriores. Guarda este documento en un lugar seguro. Las puntuaciones no son un diagnóstico médico."),
            T("Copie personnelle Sleeptrack - Données confidentielles", "Personal Sleeptrack data copy - Confidential", "Copia personal de datos Sleeptrack - Confidencial"),
            T("Page", "Page", "Página"),
            nights.Count.ToString(CultureInfo.CurrentCulture),
            habits.Count.ToString(CultureInfo.CurrentCulture),
            scores.Count.ToString(CultureInfo.CurrentCulture),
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
