namespace Sleeptrack_SaaS.Models.Entities;

/// <summary>
/// Achat de crédits (Stripe). Le cahier nomme le champ AmountUsd : ici Amount + Currency,
/// parce que l'application vend dans plusieurs devises (US-42). La devise est figée au
/// moment de l'achat : une commande passée en yens reste en yens, même si le client
/// change ensuite de langue.
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public string StripeSessionId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "CAD";
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public int CreditsGranted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
