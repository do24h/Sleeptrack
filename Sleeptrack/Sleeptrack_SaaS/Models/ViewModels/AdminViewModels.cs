
namespace Sleeptrack_SaaS.Models.ViewModels;

public record AdminReportRow(int Id, string UserEmail, DateOnly Start, DateOnly End, DateTime CreatedAt, double AvgTotal, int DaysCount);

public class AdminReportsViewModel
{
    public string? Q { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalReports { get; set; }
    public int ReportsLast30Days { get; set; }
    public int CreditsSpent { get; set; }
    public List<AdminReportRow> Items { get; set; } = new();
}

public class AdminCreditsViewModel
{
    public string Tab { get; set; } = "transactions";
    public string? Q { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int CreditsGranted { get; set; }
    public int CreditsPurchased { get; set; }
    public int CreditsSpent { get; set; }
    public decimal Revenue { get; set; }
    public int PaidOrders { get; set; }
    public int PendingOrders { get; set; }
    public List<CreditRow> Transactions { get; set; } = new();
    public List<OrderRow> Orders { get; set; } = new();
}
