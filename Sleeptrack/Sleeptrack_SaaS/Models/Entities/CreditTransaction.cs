namespace Sleeptrack_SaaS.Models.Entities;

public class CreditTransaction
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    public CreditTransactionType Type { get; set; }
    /// <summary>Positif pour FreeGrant et Purchase, négatif pour Spend.</summary>
    public int Amount { get; set; }
    /// <summary>Solde après la transaction.</summary>
    public int Balance { get; set; }
    /// <summary>Id du rapport (Spend) ou de la commande (Purchase).</summary>
    public int? ReferenceId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
