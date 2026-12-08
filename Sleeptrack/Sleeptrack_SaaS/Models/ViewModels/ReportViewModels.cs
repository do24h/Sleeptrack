using System.ComponentModel.DataAnnotations;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class ReportRequestViewModel : IValidatableObject
{
    [Required(ErrorMessage = "Validation.DateRequired"), DataType(DataType.Date)]
    public DateTime Start { get; set; } = DateTime.Today.AddDays(-29);

    [Required(ErrorMessage = "Validation.DateRequired"), DataType(DataType.Date)]
    public DateTime End { get; set; } = DateTime.Today;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (End < Start)
            yield return new ValidationResult("La date de fin doit être après la date de début.", new[] { nameof(End) });

        if ((End - Start).TotalDays > 366)
            yield return new ValidationResult("La période ne peut pas dépasser un an.", new[] { nameof(End) });
    }
}

public class ReportListItemViewModel
{
    public int Id { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasPdf { get; set; }
}

public class ReportsIndexViewModel
{
    public ReportRequestViewModel Request { get; set; } = new();
    public GenerateReportViewModel Form { get; set; } = new();
    public int CreditBalance { get; set; }
    public int Balance { get => CreditBalance; set => CreditBalance = value; }
    public bool CanGenerate => CreditBalance >= 1;
    public bool ShowInsufficientCredits { get; set; }
    public List<ReportRow> Reports { get; set; } = new();
    public List<CreditRow> Transactions { get; set; } = new();
}

public class GenerateReportViewModel : ReportRequestViewModel { }

public record ReportRow(int Id, DateOnly Start, DateOnly End, DateTime CreatedAt, decimal AvgTotal);

public record CreditRow(
    int Id,
    string UserEmail,
    CreditTransactionType Type,
    int Amount,
    int Balance,
    string? ReferenceId,
    DateTime CreatedAt);

public class ReportDetailsViewModel
{
    public Report Report { get; set; } = new();
    public ReportData Data { get; set; } = new();
    public string Email { get; set; } = string.Empty;
    public string RangeLabel { get; set; } = string.Empty;
    public string LinePath => BuildLinePath();
    public string AreaPath => BuildAreaPath();
    public IReadOnlyList<TrendDot> TrendDots => BuildTrendDots();
    public int Id { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal AverageScore { get; set; }
    public decimal DurationScore { get; set; }
    public decimal QualityScore { get; set; }
    public decimal RoutineScore { get; set; }
    public List<TrendPointViewModel> Trend { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
    public string? AiSummary { get; set; }
    public bool HasPdf { get; set; }
    public string UserEmail { get; set; } = string.Empty;   // pour « Envoyer par courriel »

    public static int Pct(double value, int max) => max <= 0
        ? 0
        : (int)Math.Clamp(Math.Round(value / max * 100), 0, 100);

    private IReadOnlyList<TrendDot> BuildTrendDots()
    {
        if (Data.Points.Count == 0) return Array.Empty<TrendDot>();
        var lastIndex = Math.Max(1, Data.Points.Count - 1);
        return Data.Points.Select((point, index) => new TrendDot(
            10 + 680d * index / lastIndex,
            245 - Math.Clamp(point.Total, 0, 100) * 2.15d)).ToList();
    }

    private string BuildLinePath() => TrendDots.Count == 0
        ? string.Empty
        : string.Join(" ", TrendDots.Select((point, index) =>
            FormattableString.Invariant($"{(index == 0 ? "M" : "L")}{point.X:0.##} {point.Y:0.##}")));

    private string BuildAreaPath() => TrendDots.Count == 0
        ? string.Empty
        : FormattableString.Invariant($"{LinePath} L{TrendDots[^1].X:0.##} 245 L{TrendDots[0].X:0.##} 245 Z");
}

public record TrendDot(double X, double Y);

public class AdminReportsViewModel
{
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalReports { get; set; }
    public int ReportsLast30Days { get; set; }
    public int CreditsSpent { get; set; }
    public List<AdminReportRow> Items { get; set; } = new();
    public AdminReportDetail? Selected { get; set; }
}

public record AdminReportRow(
    int Id, string UserEmail, DateOnly Start, DateOnly End, DateTime CreatedAt, decimal AvgTotal, int CreditsSpent);

public class AdminReportDetail
{
    public int Id { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string RangeLabel { get; set; } = string.Empty;
    public ReportData Data { get; set; } = new();
    public List<string> Recommendations { get; set; } = new();
}

public class PagerViewModel
{
    private readonly Func<int, string> _urlForPage;

    public PagerViewModel(int page, int totalPages, Func<int, string> urlForPage)
    {
        Page = Math.Max(1, page);
        TotalPages = Math.Max(1, totalPages);
        _urlForPage = urlForPage;
    }

    public int Page { get; }
    public int TotalPages { get; }
    public string UrlForPage(int page) => _urlForPage(page);
}
