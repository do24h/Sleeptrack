using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class SleepEntryFormViewModel : IValidatableObject
{
    public int? Id { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required, DataType(DataType.DateTime)]
    public DateTime Bedtime { get; set; }

    [Required, DataType(DataType.DateTime)]
    public DateTime WakeTime { get; set; }

    [Range(0, 600)]
    public int SleepOnsetMinutes { get; set; }

    [Range(0, 50)]
    public int Awakenings { get; set; }

    [Range(1, 10)]
    public int QualityRating { get; set; } = 7;

    [Range(1, 10)]
    public int RefreshmentRating { get; set; } = 7;

    [StringLength(1000)]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (WakeTime <= Bedtime)
            yield return new ValidationResult("L'heure du lever doit être après l'heure du coucher.", new[] { nameof(WakeTime) });

        if ((WakeTime - Bedtime).TotalHours > 24)
            yield return new ValidationResult("La nuit ne peut pas dépasser 24 heures.", new[] { nameof(WakeTime) });

        if (SleepOnsetMinutes > (WakeTime - Bedtime).TotalMinutes)
            yield return new ValidationResult("Le temps d'endormissement dépasse la durée de la nuit.", new[] { nameof(SleepOnsetMinutes) });
    }
}

public class SleepEntryListItemViewModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public DateTime Bedtime { get; set; }
    public DateTime WakeTime { get; set; }
    public string DurationText { get; set; } = string.Empty;   // ex. "7 h 12"
    public int QualityRating { get; set; }
    public int RefreshmentRating { get; set; }
    public decimal? TotalScore { get; set; }
}

public class SleepListViewModel
{
    public List<SleepEntryListItemViewModel> Items { get; set; } = new();
    public string? Search { get; set; }
    public int Days { get; set; } = 30;            // 7, 30 ou 90
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
