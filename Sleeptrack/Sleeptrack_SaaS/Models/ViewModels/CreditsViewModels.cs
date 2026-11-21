namespace Sleeptrack_SaaS.Models.ViewModels;

public class TransactionItemViewModel
{
    public DateTime CreatedAt { get; set; }
    public string Type { get; set; } = string.Empty;   // FreeGrant, Purchase, Spend
    public int Amount { get; set; }
    public int Balance { get; set; }
}

public class OrderItemViewModel
{
    public DateTime CreatedAt { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "CAD";
    public string Status { get; set; } = string.Empty;
    public int CreditsGranted { get; set; }
}

public class CreditsViewModel
{
    public int Balance { get; set; }
    public int PackCredits { get; set; } = 30;
    public decimal PackPrice { get; set; } = 10.00m;
    public string Currency { get; set; } = "CAD";
    public List<TransactionItemViewModel> Transactions { get; set; } = new();
    public List<OrderItemViewModel> Orders { get; set; } = new();
}

public class PaymentResultViewModel
{
    public int Balance { get; set; }
    public int CreditsAdded { get; set; }
    public int? OrderId { get; set; }
    public string? StripeReference { get; set; }
}
