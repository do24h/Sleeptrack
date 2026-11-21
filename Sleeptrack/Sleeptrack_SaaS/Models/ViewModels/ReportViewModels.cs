using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class ReportRequestViewModel : IValidatableObject
{
    [Required, DataType(DataType.Date)]
    public DateTime Start { get; set; } = DateTime.Today.AddDays(-29);

    [Required, DataType(DataType.Date)]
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
    public int CreditBalance { get; set; }
    public bool CanGenerate => CreditBalance >= 1;
    public List<ReportListItemViewModel> Reports { get; set; } = new();
}

public class ReportDetailsViewModel
{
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
}
