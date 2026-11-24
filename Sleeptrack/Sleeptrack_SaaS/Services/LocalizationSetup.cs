using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Sleeptrack_SaaS.Services;


/// US-54 — multilinguisme avec les mécanismes de localisation d'ASP.NET Core.
/// Deux notions différentes :
///   • la LANGUE DE L'INTERFACE : les textes traduits, un fichier .resx par langue.
///     Le cahier des charges en demande trois : français, anglais et espagnol.
///   • la CULTURE : le format des dates, des heures et des nombres, qui dépend du PAYS.
///     Le français du Québec (fr-CA) et celui de France (fr-FR) écrivent les dates et
///     les nombres différemment, mais partagent les mêmes textes.
/// Pour ajouter une langue d'interface (allemand, arabe, portugais…) :
///   1. ajouter SharedResource.de.resx à côté de SharedResource.cs, avec les mêmes clés ;
///   2. ajouter "de" et ses variantes dans la liste ci-dessous (ou dans appsettings.json).

public static class LocalizationSetup
{
    public static readonly string[] TranslatedLanguages = ["fr", "en", "es"];

    public const string DefaultCulture = "fr-CA";

    public const string DefaultUiCulture = "fr";

    public static readonly string[] DefaultCultures =
    [
        "fr", "fr-CA", "fr-FR", "fr-BE", "fr-CH", "fr-MA", "fr-SN",
        "en", "en-CA", "en-US", "en-GB", "en-AU", "en-IE", "en-IN", "en-NZ", "en-ZA",
        "es", "es-MX", "es-ES", "es-AR", "es-CL", "es-CO", "es-PE", "es-US"
    ];

    ///Nom du cookie de culture, lu par le sélecteur de langue (US-55, Rose)
    public static readonly string CultureCookieName = CookieRequestCultureProvider.DefaultCookieName;

    public static IServiceCollection AddSleeptrackLocalization(this IServiceCollection services)
    {
        services.AddLocalization();
        return services;
    }

    public static IMvcBuilder AddSleeptrackMvcLocalization(this IMvcBuilder mvc) =>
        mvc.AddViewLocalization()
           .AddDataAnnotationsLocalization(options =>
               options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

    public static IApplicationBuilder UseSleeptrackLocalization(this IApplicationBuilder app)
    {
        var configured = app.ApplicationServices
            .GetService<IConfiguration>()?
            .GetSection("Localization:Cultures").Get<string[]>();

        var cultures = ValidCultures(configured is { Length: > 0 } ? configured : DefaultCultures);

        var options = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(DefaultCulture, DefaultUiCulture),
            ApplyCurrentCultureToResponseHeaders = true,
            // Le choix enregistré de l'utilisateur passe avant la préférence du navigateur.
            RequestCultureProviders =
            [
                new CookieRequestCultureProvider(),
                new AcceptLanguageHeaderRequestCultureProvider()
            ]
        };
        options.AddSupportedCultures(cultures)  
               .AddSupportedUICultures(cultures);   

        return app.UseRequestLocalization(options);
    }

    public static string[] ValidCultures(IEnumerable<string> candidates) =>
        candidates.Where(IsKnownCulture).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static bool IsKnownCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture)) return false;
        try
        {
            CultureInfo.GetCultureInfo(culture);
            return true;
        }
        catch (CultureNotFoundException)
        {
            return false;
        }
    }
    public static bool IsSupported(string? culture) =>
        culture is not null && DefaultCultures.Contains(culture, StringComparer.OrdinalIgnoreCase);

    public static string CookieValue(string culture) =>
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(new CultureInfo(culture)));
    public record LanguageOption(string Culture, string NativeName, string Language, bool IsTranslated);
    public static IReadOnlyList<LanguageOption> LanguageOptions { get; } = BuildLanguageOptions();

    private static List<LanguageOption> BuildLanguageOptions() =>
        ValidCultures(DefaultCultures)
            .Select(c =>
            {
                var info = CultureInfo.GetCultureInfo(c);
                var language = info.TwoLetterISOLanguageName;
                var name = info.NativeName;
                if (name.Length > 0) name = char.ToUpper(name[0], info) + name[1..];
                return new LanguageOption(c, name, language, TranslatedLanguages.Contains(language));
            })
            .OrderBy(o => Array.IndexOf(TranslatedLanguages, o.Language))
            .ThenBy(o => o.Culture.Length)      
            .ThenBy(o => o.NativeName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
}
