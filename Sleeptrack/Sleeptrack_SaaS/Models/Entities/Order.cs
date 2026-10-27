namespace Sleeptrack_SaaS.Models.Entities
{
    public enum OrderStatus { Pending, Paid, Canceled, Failed }
    public class Order
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        //public ApplicationUser User { get; set; } = null!;
        public string? StripeSessionId { get; set; }
        public decimal AmountUsd { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public int CreditsGranted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

