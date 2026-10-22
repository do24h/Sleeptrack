using System.ComponentModel.DataAnnotations;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class GenerateReportViewModel
{
    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Début de la période")]
    public DateOnly? Start { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Fin de la période")]
    public DateOnly? End { get; set; }
}

public record ReportRow(int Id, DateOnly Start, DateOnly End, DateTime CreatedAt, double AvgTotal);

public record CreditRow(int Id, string UserEmail, CreditTransactionType Type, int Amount, int Balance,
    string? ReferenceId, DateTime CreatedAt);

public record OrderRow(int Id, string UserEmail, decimal AmountUsd, OrderStatus Status, int CreditsGranted,
    string? StripeSessionId, DateTime CreatedAt);

public class ReportsIndexViewModel
{
    public int Balance { get; set; }
    public GenerateReportViewModel Form { get; set; } = new();
    public List<ReportRow> Reports { get; set; } = new();
    public List<CreditRow> Transactions { get; set; } = new();
}

public class ReportDetailsViewModel
{
    public Report Report { get; set; } = null!;
    public ReportData Data { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();

    public IEnumerable<string> Labels => Data.Points.Select(p => p.Date.ToString("yyyy-MM-dd"));
    public IEnumerable<int> Totals => Data.Points.Select(p => p.Total);
    public IEnumerable<int> Habits => Data.Points.Select(p => p.Habit);

    public static int Pct(double value, int max) => max == 0 ? 0 : (int)Math.Round(value / max * 100);
}

public class BuyCreditsViewModel
{
    public int Balance { get; set; }
    public int PackSize { get; set; } = SleeptrackRules.CreditPackSize;
    public decimal PriceUsd { get; set; } = SleeptrackRules.CreditPackPriceUsd;
}

public class PagerViewModel(int page, int totalPages, Func<int, string> urlForPage)
{
    public int Page { get; } = page;
    public int TotalPages { get; } = totalPages;
    public Func<int, string> UrlForPage { get; } = urlForPage;
}

public static class DisplayHelpers
{
    public static string Label(CreditTransactionType t) => t switch
    {
        CreditTransactionType.FreeGrant => "Crédits gratuits",
        CreditTransactionType.Purchase => "Achat",
        CreditTransactionType.Spend => "Rapport généré",
        _ => t.ToString()
    };

    public static string Label(OrderStatus s) => s switch
    {
        OrderStatus.Pending => "En attente",
        OrderStatus.Paid => "Payée",
        OrderStatus.Canceled => "Annulée",
        OrderStatus.Failed => "Échouée",
        _ => s.ToString()
    };

    public static string BadgeClass(OrderStatus s) => s switch
    {
        OrderStatus.Paid => "badge badge-ok",
        OrderStatus.Pending => "badge badge-wait",
        _ => "badge badge-bad"
    };
}
