using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Sleeptrack_SaaS.Models.ViewModels;

// Les ErrorMessage sont des CLÉS du fichier de ressources (Resources/SharedResource*.resx) :
// elles s'affichent en français, en anglais ou en espagnol selon la langue de l'utilisateur (US-54).
public class HabitEntryFormViewModel
{
    [JsonIgnore]
    public int? Id { get; set; }

    [BindNever, JsonIgnore]
    public decimal? HabitScore { get; set; }

    [Required(ErrorMessage = "Validation.DateRequired")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime Date { get; set; }

    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    public TimeSpan? CaffeineLastTime { get; set; }


    // Correction — ces quatre champs étaient des int NON nullables valant 0 par défaut.
    // Conséquence : le formulaire s'ouvrait avec « 0 » déjà inscrit, [Required] ne
    // pouvait jamais se déclencher (0 n'est pas null), et une journée se créait sans
    // que personne n'ait rien saisi.
    //
    // En int?, le champ s'ouvre VIDE et [Required] fait son travail : « Ce champ est
    // obligatoire. », en rouge, dans la langue de l'interface. Le service convertit en
    // 0 au moment d'écrire en base, donc l'entité et le calcul du score ne changent pas.
    //
    // StressLevel reste un int : c'est une glissière, elle a toujours une valeur.
    [Required(ErrorMessage = "Validation.Required")]
    [Range(0, 20, ErrorMessage = "Validation.NumberRange")]
    public int? AlcoholDrinks { get; set; }

    [Required(ErrorMessage = "Validation.Required")]
    [Range(0, 600, ErrorMessage = "Validation.NumberRange")]
    public int? ScreenMinutesBeforeBed { get; set; }

    [Required(ErrorMessage = "Validation.Required")]
    [Range(0, 480, ErrorMessage = "Validation.NumberRange")]
    public int? ExerciseMinutes { get; set; }

    [Range(1, 10, ErrorMessage = "Validation.Rating")]
    public int StressLevel { get; set; } = 5;

    [Required(ErrorMessage = "Validation.Required")]
    [Range(0, 480, ErrorMessage = "Validation.NumberRange")]
    public int? NapMinutes { get; set; }

    [StringLength(1000, ErrorMessage = "Validation.NotesTooLong")]
    public string? Notes { get; set; }

    public IEnumerable<(string Field, string Resource)> GetJournalErrors(DateTime today)
    {
        if (Date == default)
            yield return (nameof(Date), "Validation.DateRequired");
        else if (Date.Date > today)
            yield return (nameof(Date), "Validation.DateFuture");
        else if (Date.Date < today.AddYears(-5))
            yield return (nameof(Date), "Validation.DateTooOld");

        if (CaffeineLastTime is TimeSpan time && (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1)))
            yield return (nameof(CaffeineLastTime), "Validation.HabitTime");
    }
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
