namespace Sleeptrack_SaaS.Models.ViewModels;

public record AdminReportRow(int Id, string UserEmail, DateOnly Start, DateOnly End, DateTime CreatedAt, double AvgTotal, int DaysCount);

/// <summary>Panneau « Détail du rapport » de l'écran Admin · Rapports (maquette 8).</summary>
public class AdminReportDetail
{
    public int Id { get; set; }
    public string UserEmail { get; set; } = "";
    public string RangeLabel { get; set; } = "";
    public ReportData Data { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

public class AdminReportsViewModel
{
    public string? Q { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalReports { get; set; }
    public int ReportsLast30Days { get; set; }
    public int CreditsSpent { get; set; }
    public List<AdminReportRow> Items { get; set; } = new();
    public AdminReportDetail? Selected { get; set; }
}

public class AdminCreditsViewModel
{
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

    /// <summary>Crédits octroyés = gratuits + achetés.</summary>
    public int CreditsAwarded => CreditsGranted + CreditsPurchased;
}
