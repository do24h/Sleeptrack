namespace Sleeptrack_SaaS.Models.Entities
{
    public enum CreditTransactionType { FreeGrant, Purchase, Spend }
    public class CreditTransactioncs
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        //public ApplicationUser User { get; set; } = null!;
        public CreditTransactionType Type { get; set; }

        public int Amount { get; set; }
        public int Balance { get; set; }

        public string? ReferenceId { get; set; }   
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
