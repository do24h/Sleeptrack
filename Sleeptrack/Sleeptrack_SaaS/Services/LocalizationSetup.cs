using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Sleeptrack_SaaS.Services;


/// US-54 — multilinguisme avec les mécanismes de localisation d'ASP.NET Core.
/// Deux notions différentes :
///   • la LANGUE DE L'INTERFACE : les textes traduits, un fichier .resx par langue.
///     Le cahier des charges en demande trois : français, anglais et espagnol.
///     Nous en ajoutons d'autres pour les communautés montréalaises (arabe, mandarin,
///     japonais, hindi, ourdou, créole haïtien…).
///   • la CULTURE : le format des dates, des heures et des nombres, qui dépend du PAYS.
///     Le français du Québec (fr-CA) et celui de France (fr-FR) écrivent les dates et
///     les nombres différemment, mais partagent les mêmes textes.
/// Pour ajouter une langue d'interface :
///   1. ajouter SharedResource.XX.resx à côté de SharedResource.cs, avec les mêmes clés ;
///   2. ajouter "XX" dans TranslatedLanguages ;
///   3. ajouter "XX" et ses variantes de pays dans DefaultCultures ;
///   4. ajouter la culture à proposer dans SelectableCultures.
/// Aucune vue n'est à modifier : le sélecteur et la page Préférences lisent ces listes.

public static class LocalizationSetup
{
    /// Les langues pour lesquelles un SharedResource.XX.resx existe réellement.
    /// C'est cette liste, et elle seule, qui décide de ce que l'utilisateur peut choisir.
    public static readonly string[] TranslatedLanguages =
        ["fr", "en", "es", "ar", "ja", "zh", "hi", "ur", "ht"];

    public const string DefaultCulture = "fr-CA";

    public const string DefaultUiCulture = "fr";

    public static readonly string[] DefaultCultures =
    [
        "fr", "fr-CA", "fr-FR", "fr-BE", "fr-CH", "fr-MA", "fr-SN",
        "en", "en-CA", "en-US", "en-GB", "en-AU", "en-IE", "en-IN", "en-NZ", "en-ZA",
        "es", "es-MX", "es-ES", "es-AR", "es-CL", "es-CO", "es-PE", "es-US",
        "ar", "ar-MA", "ar-DZ", "ar-TN", "ar-EG", "ar-SA", "ar-AE", "ar-LB", "ar-SY", "ar-JO",
        "ja", "ja-JP",
        "zh", "zh-CN", "zh-Hans", "zh-SG",
        "hi", "hi-IN",
        "ur", "ur-PK", "ur-IN",
        "ht", "ht-HT"
    ];

    /// La culture proposée dans le sélecteur pour chaque langue traduite. Elle fixe le
    /// format des dates et des nombres : on garde fr-CA (2026-12-03) et non fr (03/12/2026),
    /// parce que l'application est québécoise. Une culture dont la langue n'est pas encore
    /// traduite est simplement ignorée, on peut donc préparer la liste à l'avance.
    public static readonly string[] SelectableCultures =
    [
        "fr-CA", "en-CA", "en-US", "es-ES", "ar-MA", "ja-JP", "zh-CN", "hi-IN", "ur-PK", "ht-HT"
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

    /// Ce que le sélecteur de langue et la page Préférences affichent : une entrée par
    /// langue réellement traduite, dans l'ordre de TranslatedLanguages, avec son nom
    /// écrit dans cette langue (Français, English, Español, العربية…).
    public static IReadOnlyList<LanguageOption> SelectableLanguages { get; } = BuildSelectableLanguages();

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

    private static List<LanguageOption> BuildSelectableLanguages() =>
        ValidCultures(SelectableCultures)
            .Select(CultureInfo.GetCultureInfo)
            .Where(info => TranslatedLanguages.Contains(info.TwoLetterISOLanguageName, StringComparer.OrdinalIgnoreCase))
            .Select(info =>
            {
                var language = info.TwoLetterISOLanguageName;

                // Le nom de la LANGUE quand elle n'a qu'une culture proposée
                // (« Français »), celui de la CULTURE quand elle en a plusieurs
                // (« English (Canada) » et « English (United States) »), sans quoi
                // les deux entrées anglaises seraient impossibles à distinguer.
                var plusieurs = ValidCultures(SelectableCultures)
                    .Count(c => string.Equals(CultureInfo.GetCultureInfo(c).TwoLetterISOLanguageName,
                                              language, StringComparison.OrdinalIgnoreCase)) > 1;

                var source = plusieurs || !IsKnownCulture(language)
                    ? info
                    : CultureInfo.GetCultureInfo(language);
                var name = source.NativeName;
                if (name.Length > 0) name = char.ToUpper(name[0], source) + name[1..];
                return new LanguageOption(info.Name, name, language, true);
            })
            // On ne réduit plus à une entrée par langue. L'anglais en a deux —
            // en-CA et en-US — parce qu'elles ne diffèrent pas seulement par le
            // format des dates : la devise suit la culture, donc « English (Canada) »
            // affiche des dollars canadiens et « English (United States) » des
            // dollars américains. Voir Currencies.ByCulture.
            .OrderBy(o => Array.IndexOf(TranslatedLanguages, o.Language))
            .ThenBy(o => o.Culture, StringComparer.OrdinalIgnoreCase)
            .ToList();
}
