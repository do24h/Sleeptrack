using System.ComponentModel.DataAnnotations;

namespace Sleeptrack_SaaS.Models.ViewModels;

public class HabitEntryFormViewModel
{
    public int? Id { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [DataType(DataType.Time)]
    public TimeSpan? CaffeineLastTime { get; set; }

    [Range(0, 50)]
    public int AlcoholDrinks { get; set; }

    [Range(0, 600)]
    public int ScreenMinutesBeforeBed { get; set; }

    [Range(0, 600)]
    public int ExerciseMinutes { get; set; }

    [Range(1, 10)]
    public int StressLevel { get; set; } = 5;

    [Range(0, 600)]
    public int NapMinutes { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class HabitEntryListItemViewModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public TimeSpan? CaffeineLastTime { get; set; }
    public int AlcoholDrinks { get; set; }
    public int ScreenMinutesBeforeBed { get; set; }
    public int ExerciseMinutes { get; set; }
    public int StressLevel { get; set; }
    public int NapMinutes { get; set; }
    public decimal? HabitScore { get; set; }
}

public class HabitListViewModel
{
    public List<HabitEntryListItemViewModel> Items { get; set; } = new();
    public string? Search { get; set; }
    public int Days { get; set; } = 30;
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
