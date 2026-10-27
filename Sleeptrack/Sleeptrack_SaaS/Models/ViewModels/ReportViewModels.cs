using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class GenerateReportViewModel
{
    [Required(ErrorMessage = "La date de début est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Début")]
    public DateOnly? Start { get; set; }

    [Required(ErrorMessage = "La date de fin est obligatoire.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Fin")]
    public DateOnly? End { get; set; }
}

public record ReportRow(int Id, DateOnly Start, DateOnly End, DateTime CreatedAt, double AvgTotal);

public record CreditRow(int Id, string UserEmail, CreditTransactionType Type, int Amount, int Balance,
    string? ReferenceId, DateTime CreatedAt);

public record OrderRow(int Id, string UserEmail, decimal AmountUsd, OrderStatus Status, int CreditsGranted,
    string? StripeSessionId, DateTime CreatedAt);

public record PurchaseRow(DateOnly Date, int Credits, decimal AmountUsd, OrderStatus Status);

public class ReportsIndexViewModel
{
    public int Balance { get; set; }
    public GenerateReportViewModel Form { get; set; } = new();
    public List<ReportRow> Reports { get; set; } = new();
    public List<CreditRow> Transactions { get; set; } = new();

    public bool ShowInsufficientCredits { get; set; }
}

public class ReportDetailsViewModel
{
    public Report Report { get; set; } = null!;
    public ReportData Data { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string Email { get; set; } = "";

    public string RangeLabel => DisplayHelpers.Range(Report.DateRangeStart, Report.DateRangeEnd);

    public static int Pct(double value, int max) => max == 0 ? 0 : (int)Math.Round(value / max * 100);

   
    private const double Left = 20, Right = 680, Top = 30, Bottom = 245;

    private static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    public IReadOnlyList<(string X, string Y)> TrendDots
    {
        get
        {
            var pts = Data.Points;
            var n = pts.Count;
            var result = new List<(string X, string Y)>(n);
            for (var i = 0; i < n; i++)
            {
                var x = n == 1 ? (Left + Right) / 2 : Left + i * (Right - Left) / (n - 1);
                var y = Bottom - Math.Clamp(pts[i].Total, 0, 100) / 100.0 * (Bottom - Top);
                result.Add((F(x), F(y)));
            }
            return result;
        }
    }

    public string LinePath =>
        string.Join(" ", TrendDots.Select((p, i) => (i == 0 ? "M" : "L") + p.X + " " + p.Y));

    public string AreaPath
    {
        get
        {
            var d = TrendDots;
            if (d.Count == 0) return "";
            return LinePath + $" L{d[^1].X} {F(Bottom)} L{d[0].X} {F(Bottom)} Z";
        }
    }
}

public class BuyCreditsViewModel
{
    public int Balance { get; set; }
    public int PackSize { get; set; } = SleeptrackRules.CreditPackSize;
    public decimal PriceUsd { get; set; } = SleeptrackRules.CreditPackPriceUsd;
    public List<PurchaseRow> Purchases { get; set; } = new();
    public int NewBalance => Balance + PackSize;
}

public class PagerViewModel(int page, int totalPages, Func<int, string> urlForPage)
{
    public int Page { get; } = page;
    public int TotalPages { get; } = totalPages;
    public Func<int, string> UrlForPage { get; } = urlForPage;
}

public static class DisplayHelpers
{
    public static readonly CultureInfo Fr = new("fr-CA");

    
    public static string Money(decimal value) => $"{value.ToString("N2", Fr)} {SleeptrackRules.CurrencyLabel}";

    
    public static string Price(decimal value) =>
        value % 1 == 0 ? $"{value:0} {SleeptrackRules.CurrencyLabel}" : Money(value);

    
    public static string Range(DateOnly start, DateOnly end)
    {
        var endMonth = end.ToString("MMM", Fr).TrimEnd('.');
        if (start.Month == end.Month && start.Year == end.Year)
            return $"{start.Day:00}–{end.Day:00} {endMonth}";
        var startMonth = start.ToString("MMM", Fr).TrimEnd('.');
        return $"{start.Day:00} {startMonth} – {end.Day:00} {endMonth}";
    }

    public static string Short(string? value, int length = 12) =>
        string.IsNullOrEmpty(value) ? "—" : value.Length <= length ? value : value[..length] + "…";

    public static string Label(CreditTransactionType t) => t switch
    {
        CreditTransactionType.FreeGrant => "FreeGrant",
        CreditTransactionType.Purchase => "Purchase",
        CreditTransactionType.Spend => "Spend",
        _ => t.ToString()
    };

    public static string FrLabel(CreditTransactionType t) => t switch
    {
        CreditTransactionType.FreeGrant => "Crédits gratuits",
        CreditTransactionType.Purchase => "Achat de crédits",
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
        OrderStatus.Paid => "yu-badge yu-badge--ok",
        OrderStatus.Pending => "yu-badge yu-badge--wait",
        _ => "yu-badge yu-badge--bad"
    };
}
