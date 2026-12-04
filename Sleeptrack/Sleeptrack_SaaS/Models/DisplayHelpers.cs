using System.Globalization;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models;

public static class DisplayHelpers
{
    private static readonly CultureInfo FrenchCanada = CultureInfo.GetCultureInfo("fr-CA");

    /// Culture française, conservée pour le code qui reste en français (PDF, courriels).
    public static CultureInfo Fr => FrenchCanada;

    /// US-54 — un nombre garde l'ordre gauche-à-droite même au milieu d'un texte arabe.
    /// U+2066 et U+2069 sont deux caractères invisibles qui isolent le nombre de son
    /// voisinage : sans eux, « 10,00 CAD » s'affiche « CAD 10,00 » en arabe.
    private static string Ltr(string value) => $"⁦{value}⁩";

    /// US-42 — un montant dans sa devise. Le code ISO (CAD, JPY) ne se traduit pas. Le nombre de décimales vient de la devise
    /// elle-même : le yen s'écrit « 1 500 JPY », pas « 1 500,00 JPY ».
    /// Sans devise précisée, on prend celle de la langue affichée.
    public static string Money(decimal amount, string? currency = null)
    {
        var devise = Currencies.Find(currency ?? Currencies.Current.Code);
        return Ltr($"{amount.ToString("N" + devise.Decimals, CultureInfo.CurrentCulture)} {devise.Code}");
    }

    /// Le prix du paquet de crédits dans une devise donnée.
    public static string Money(CurrencyOption currency) => Money(currency.PackPrice, currency.Code);

    /// Un entier formaté selon la culture courante, lui aussi isolé en gauche-à-droite.
    public static string Number(long value) => Ltr(value.ToString("N0", CultureInfo.CurrentCulture));

    public static string Range(DateOnly start, DateOnly end) =>
        Ltr($"{start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} – {end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

    public static string Range(DateTime start, DateTime end) =>
        Range(DateOnly.FromDateTime(start), DateOnly.FromDateTime(end));

    public static string Short(string? value) => string.IsNullOrEmpty(value) || value.Length <= 18
        ? value ?? string.Empty
        : $"{value[..8]}…{value[^7..]}";

    /// US-54 — la clé de ressource qui nomme ce type de transaction. Les vues écrivent
    /// @L[DisplayHelpers.LabelKey(x)] : le texte vit dans les .resx, plus dans le C#.
    public static string LabelKey(CreditTransactionType type) => type switch
    {
        CreditTransactionType.FreeGrant => "Credits.TypeFreeGrant",
        CreditTransactionType.Purchase => "Credits.TypePurchase",
        _ => "Credits.TypeSpend"
    };

    /// Idem pour le statut d'une commande Stripe.
    public static string LabelKey(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Credits.StatusPending",
        OrderStatus.Paid => "Credits.StatusPaid",
        OrderStatus.Failed => "Credits.StatusFailed",
        _ => "Credits.StatusCanceled"
    };

    /// US-53/US-54 — une recommandation de rapport.
    /// Les rapports generes avant la traduction ont la phrase francaise enregistree en
    /// clair dans RecommendationsJson ; ceux generes apres ont une cle de ressource,
    /// suivie au besoin de « |valeur » pour le nombre de points. Une cle ne contient
    /// jamais d'espace : c'est ce qui permet de distinguer les deux sans migration.
    public static string Advice(IStringLocalizer<SharedResource> localizer, string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored) || stored.Contains(' ')) return stored ?? string.Empty;

        var parts = stored.Split('|', 2);
        if (parts.Length == 1) return localizer[parts[0]].Value;

        // Le nombre est stocke en invariant pour rester stable en base, puis remis au
        // format de la langue affichee : « 11.5 » devient « 11,5 » en francais.
        return double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var n)
            ? localizer[parts[0], n.ToString("0.#", CultureInfo.CurrentCulture)].Value
            : localizer[parts[0], parts[1]].Value;
    }

    public static string BadgeClass(OrderStatus status) => status switch
    {
        OrderStatus.Paid => "badge badge--success",
        OrderStatus.Pending => "badge badge--warning",
        OrderStatus.Failed or OrderStatus.Canceled => "badge badge--danger",
        _ => "badge"
    };

    public static string BadgeClass(object? status) => status is OrderStatus orderStatus
        ? BadgeClass(orderStatus)
        : "badge";
}
