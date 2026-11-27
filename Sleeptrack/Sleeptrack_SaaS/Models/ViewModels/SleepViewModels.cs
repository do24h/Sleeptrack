using System.ComponentModel.DataAnnotations;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class SleepEntryFormViewModel
{
    [Required(ErrorMessage = "Validation.DateRequired")]
    public DateTime? Date { get; set; }

    [Required(ErrorMessage = "Nights.BedtimeRequired")]
    public TimeOnly? Bedtime { get; set; }

    [Required(ErrorMessage = "Nights.WakeTimeRequired")]
    public TimeOnly? WakeTime { get; set; }

    [Range(0, 300, ErrorMessage = "Validation.NumberRange")]
    public int? SleepOnsetMinutes { get; set; }

    [Range(0, 20, ErrorMessage = "Validation.NumberRange")]
    public int? Awakenings { get; set; }

    [Required(ErrorMessage = "Nights.RatingRequired")]
    [Range(1, 10, ErrorMessage = "Validation.Rating")]
    public int? QualityRating { get; set; }

    [Required(ErrorMessage = "Nights.RatingRequired")]
    [Range(1, 10, ErrorMessage = "Validation.Rating")]
    public int? RefreshmentRating { get; set; }

    [StringLength(1000, ErrorMessage = "Validation.NotesTooLong")]
    public string? Notes { get; set; }
}

public record SleepNightViewModel(SleepEntry Entry, decimal? Score, int MinutesAsleep, bool InsufficientData,
    decimal? DurationScore, decimal? QualityScore, decimal? RoutineScore);

public record SleepListViewModel(IReadOnlyList<SleepNightViewModel> Items, DateTime? Date, string? Search, int Days, int Page, int TotalPages);
