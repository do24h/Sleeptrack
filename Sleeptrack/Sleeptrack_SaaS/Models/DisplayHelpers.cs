using System.Globalization;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models;

public static class DisplayHelpers
{
    private static readonly CultureInfo FrenchCanada = CultureInfo.GetCultureInfo("fr-CA");

    public static CultureInfo Fr => FrenchCanada;

    public static string Price(decimal amount) => $"{amount.ToString("N2", FrenchCanada)} $ US";

    public static string Money(decimal amount) => Price(amount);

    public static string Money(decimal amount, string? currency) => currency?.ToUpperInvariant() switch
    {
        "CAD" => $"{amount.ToString("N2", FrenchCanada)} $ CA",
        "USD" => Price(amount),
        _ => $"{amount.ToString("N2", FrenchCanada)} {currency}".TrimEnd()
    };

    public static string Range(DateOnly start, DateOnly end) =>
        $"{start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} – {end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

    public static string Range(DateTime start, DateTime end) =>
        Range(DateOnly.FromDateTime(start), DateOnly.FromDateTime(end));

    public static string Short(string? value) => string.IsNullOrEmpty(value) || value.Length <= 18
        ? value ?? string.Empty
        : $"{value[..8]}…{value[^7..]}";

    public static string Label(object? value) => value switch
    {
        CreditTransactionType.FreeGrant => "Crédits offerts",
        CreditTransactionType.Purchase => "Achat",
        CreditTransactionType.Spend => "Dépense",
        OrderStatus.Pending => "En attente",
        OrderStatus.Paid => "Payée",
        OrderStatus.Failed => "Échouée",
        OrderStatus.Canceled => "Annulée",
        null => string.Empty,
        _ => value.ToString() ?? string.Empty
    };

    public static string FrLabel(object? value) => Label(value);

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
