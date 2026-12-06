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
/// US-42 / US-54 — la devise affichée.
///
/// Par défaut elle suit la langue de l'interface, comme avant. Depuis la correction,
/// elle peut aussi être choisie explicitement dans la page Préférences : un Canadien
/// qui veut payer en USD n'a plus à changer la langue de toute l'application pour ça.
/// Le choix explicite, quand il existe, l'emporte sur la langue.
/// </summary>
public static class Currencies
{
    public const string DefaultCode = "CAD";

    /// Valeur enregistrée quand l'utilisateur laisse la devise suivre la langue.
    public const string FollowLanguage = "auto";

    public const string CookieName = "Sleeptrack.Currency";

    /// Le prix n'est PAS converti depuis une devise de référence : chaque marché a le
    /// sien, décidé par le propriétaire du produit. Un montant recalculé chaque jour
    /// selon le marché des changes serait imprévisible pour le client et impossible
    /// à annoncer. C'est le seul endroit à modifier pour ajuster un prix.
    private static readonly CurrencyOption[] All =
    [
        new("CAD",   14m, 2),
        new("USD",   10m, 2),
        new("EUR",    9m, 2),
        new("MAD",  100m, 2),
        new("JPY", 1500m, 0),
        new("CNY",   70m, 2),
        new("INR",  850m, 2),
        new("PKR", 2800m, 0),
        new("HTG", 1300m, 2)
    ];

    /// Ce que la page Préférences propose, dans l'ordre du catalogue.
    public static IReadOnlyList<CurrencyOption> Selectable => All;

    /// La devise retenue à défaut de choix explicite. Le sélecteur de langue épingle une
    /// culture régionale par langue — fr-CA, en-CA, es-ES… — donc « anglais » signifie ici
    /// « anglais canadien ». On passe par la langue et non par la région, parce que la page
    /// Préférences enregistre une culture neutre (« ja ») là où le sélecteur en enregistre
    /// une régionale (« ja-JP ») : la langue est le seul élément présent dans les deux cas.
    /// Devises attachées à une culture précise, consultées AVANT la langue.
    /// C'est ce qui distingue « English (Canada) » de « English (United States) » :
    /// même langue, même traduction, devise différente.
    private static readonly Dictionary<string, string> ByCulture = new(StringComparer.OrdinalIgnoreCase)
    {
        ["en-US"] = "USD",
        ["en-CA"] = "CAD"
    };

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

    /// Le choix explicite de la requête en cours.
    ///
    /// AsyncLocal, et non un champ statique : une application web traite plusieurs
    /// requêtes en parallèle, et un statique ordinaire ferait voir à un utilisateur la
    /// devise d'un autre. C'est exactement le mécanisme de CultureInfo.CurrentUICulture,
    /// dont cette classe dépendait déjà — on reste donc sur le même modèle.
    private static readonly AsyncLocal<string?> Chosen = new();

    public static CurrencyOption Default => Find(DefaultCode);

    /// <summary>Fixe la devise de la requête en cours. Null ou « auto » = suivre la langue.</summary>
    public static void UseForRequest(string? code) =>
        Chosen.Value = IsSelectable(code) ? code : null;

    /// <summary>Le code enregistré pour la requête, ou « auto » si la devise suit la langue.</summary>
    public static string ChosenCode => Chosen.Value ?? FollowLanguage;

    /// La devise à afficher : le choix explicite s'il existe, sinon celle de la langue.
    public static CurrencyOption Current =>
        Chosen.Value is { } code
            ? Find(code)
            : ForCulture(CultureInfo.CurrentUICulture);

    /// <summary>La devise d'une culture : sa règle propre si elle en a une, sinon celle de sa langue.</summary>
    public static CurrencyOption ForCulture(CultureInfo culture) =>
        ByCulture.TryGetValue(culture.Name, out var code)
            ? Find(code)
            : ForLanguage(culture.TwoLetterISOLanguageName);

    public static CurrencyOption ForLanguage(string? language) =>
        language is not null && ByLanguage.TryGetValue(language, out var code)
            ? Find(code)
            : Find(DefaultCode);

    /// <summary>Vrai si ce code figure au catalogue. « auto » n'en fait pas partie.</summary>
    public static bool IsSelectable(string? code) =>
        !string.IsNullOrWhiteSpace(code)
        && All.Any(currency => string.Equals(currency.Code, code, StringComparison.OrdinalIgnoreCase));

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
