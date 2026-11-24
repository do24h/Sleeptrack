using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public enum HabitSaveStatus
{
    Created,
    DuplicateDate
}
public interface IHabitService
{
    //US-23 — historique filtré et paginé, du plus récent au plus ancien
    Task<HabitListViewModel> GetHistoryAsync(string userId, string? search, int days, int page,
        DateTime today, CancellationToken ct = default);

    //US-22 — crée une journée d'habitudes 
    Task<HabitSaveStatus> CreateAsync(string userId, HabitEntryFormViewModel form, CancellationToken ct = default);
    Task<HabitEntryFormViewModel?> FindAsync(string userId, int id, CancellationToken ct = default);
}
