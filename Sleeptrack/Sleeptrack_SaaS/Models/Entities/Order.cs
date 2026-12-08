namespace Sleeptrack_SaaS.Models.Entities;

// Commande de crédits dont la devise est fixée à l’achat.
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
