using System.Globalization;

namespace Sleeptrack_SaaS.Models;

/// <summary>
/// US-42 — une devise proposée par l'application.
/// </summary>
/// <param name="Code">Code ISO 4217 : il ne se traduit pas.</param>
/// <param name="PackPrice">Prix du paquet de crédits dans cette devise.</param>
/// <param name="Decimals">Le yen et la roupie pakistanaise s'écrivent sans décimales.</param>
public record CurrencyOption(string Code, decimal PackPrice, int Decimals);

/// <summary>
/// US-42 / US-54 — la devise affichée suit la langue de l'interface.
/// </summary>
public static class Currencies
{
    public const string DefaultCode = "CAD";

    /// Le prix n'est PAS converti depuis une devise de référence : chaque marché a le
    /// sien, décidé par le propriétaire du produit. Un montant recalculé chaque jour
    /// selon le marché des changes serait imprévisible pour le client et impossible
    /// à annoncer. C'est le seul endroit à modifier pour ajuster un prix.
    private static readonly CurrencyOption[] All =
    [
        new("CAD",   14m, 2),
        new("EUR",    9m, 2),
        new("MAD",  100m, 2),
        new("JPY", 1500m, 0),
        new("CNY",   70m, 2),
        new("INR",  850m, 2),
        new("PKR", 2800m, 0),
        new("HTG", 1300m, 2),
        new("USD",   10m, 2)
    ];

    /// La devise suit la langue affichée. Le sélecteur de langue épingle une culture
    /// régionale par langue — fr-CA, en-CA, es-ES, ar-MA, ja-JP… — donc « anglais »
    /// signifie ici « anglais canadien » et non « américain ».
    /// On passe par la langue et non par la région, parce que la page Préférences
    /// enregistre une culture neutre (« ja ») là où le sélecteur en enregistre une
    /// régionale (« ja-JP ») : la langue est le seul élément présent dans les deux cas.
    private static readonly Dictionary<string, string> ByLanguage = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fr"] = "CAD",
        ["en"] = "CAD",
        ["es"] = "EUR",
        ["ar"] = "MAD",
        ["ja"] = "JPY",
        ["zh"] = "CNY",
        ["hi"] = "INR",
        ["ur"] = "PKR",
        ["ht"] = "HTG"
    };

    public static CurrencyOption Default => Find(DefaultCode);

    /// La devise de la langue actuellement affichée.
    public static CurrencyOption Current =>
        ForLanguage(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    public static CurrencyOption ForLanguage(string? language) =>
        language is not null && ByLanguage.TryGetValue(language, out var code)
            ? Find(code)
            : Find(DefaultCode);

    /// Une commande enregistrée garde la devise de son achat : on la retrouve par son
    /// code. Un code inconnu — une vieille donnée, ou une devise retirée du catalogue —
    /// est affiché tel quel avec deux décimales plutôt que remplacé en silence.
    public static CurrencyOption Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return All.First(currency => currency.Code == DefaultCode);

        return All.FirstOrDefault(currency =>
                   string.Equals(currency.Code, code, StringComparison.OrdinalIgnoreCase))
               ?? new CurrencyOption(code.ToUpperInvariant(), 0m, 2);
    }
}
