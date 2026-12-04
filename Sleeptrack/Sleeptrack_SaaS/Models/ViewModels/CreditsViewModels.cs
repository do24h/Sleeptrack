namespace Sleeptrack_SaaS.Models.ViewModels;

using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;

public class TransactionItemViewModel
{
    public DateTime CreatedAt { get; set; }
    public CreditTransactionType Type { get; set; }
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

public class BuyCreditsViewModel
{
    public int Balance { get; set; }
    public int PackSize { get; set; } = 30;
    public decimal Price { get; set; }
    public string Currency { get; set; } = Currencies.DefaultCode;
    public int NewBalance => Balance + PackSize;
    public List<PurchaseRow> Purchases { get; set; } = new();
    public List<TransactionItemViewModel> Transactions { get; set; } = new();
}

public record PurchaseRow(DateOnly Date, int Credits, decimal Amount, string Currency, OrderStatus Status);

public class AdminCreditsViewModel
{
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int CreditsAwarded { get; set; }
    public int CreditsPurchased { get; set; }
    public int CreditsSpent { get; set; }
    /// US-42 — on ne peut pas additionner des yens et des euros : les revenus sont
    /// groupés par devise, comme le tableau de bord le fait déjà.
    public List<AdminRevenue> Revenue { get; set; } = new();
    public int PaidOrders { get; set; }
    public int PendingOrders { get; set; }
    public List<CreditRow> Transactions { get; set; } = new();
    public List<OrderRow> Orders { get; set; } = new();
}

public record OrderRow(
    int Id,
    string UserEmail,
    decimal Amount,
    string Currency,
    OrderStatus Status,
    int CreditsGranted,
    string StripeSessionId,
    DateTime CreatedAt);
