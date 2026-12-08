namespace Sleeptrack_SaaS.Models.Entities;

public class CreditTransaction
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public CreditTransactionType Type { get; set; }
    // Positif pour FreeGrant et Purchase, négatif pour Spend.
    public int Amount { get; set; }
    // Solde après la transaction.
    public int Balance { get; set; }
    // Id du rapport (Spend) ou de la commande (Purchase).
    public int? ReferenceId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
