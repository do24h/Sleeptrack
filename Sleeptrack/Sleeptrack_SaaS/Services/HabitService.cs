using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public class HabitService(AppDbContext db) : IHabitService
{
    public const int PageSize = 20;

    public static readonly int[] AllowedDays = [7, 30, 90, 0];

    // ---------------- US-23 : historique ----------------
    public async Task<HabitListViewModel> GetHistoryAsync(string userId, string? search, int days, int page,
        DateTime today, CancellationToken ct = default)
    {
        if (!AllowedDays.Contains(days)) days = 30;
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        var query = db.HabitEntries.AsNoTracking().Where(h => h.UserId == userId);

        if (days > 0)
        {
            var from = today.Date.AddDays(-(days - 1));
            query = query.Where(h => h.Date >= from);
        }

        if (search is not null)
        {
            if (DateTime.TryParse(search, out var searchedDate))
            {
                var day = searchedDate.Date;
                query = query.Where(h => h.Date == day);
            }
            else
            {
                var pattern = $"%{search}%";
                query = query.Where(h => h.Notes != null && EF.Functions.Like(h.Notes, pattern));
            }
        }

        var count = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .OrderByDescending(h => h.Date)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(h => new HabitEntryListItemViewModel
            {
                Id = h.Id,
                Date = h.Date,
                CaffeineLastTime = h.CaffeineLastTime,
                AlcoholDrinks = h.AlcoholDrinks,
                ScreenMinutesBeforeBed = h.ScreenMinutesBeforeBed,
                ExerciseMinutes = h.ExerciseMinutes,
                StressLevel = h.StressLevel,
                NapMinutes = h.NapMinutes,
                // Le score d'habitudes vient du moteur de scoring (US-29, Doha) 
                HabitScore = db.SleepScores
                    .Where(s => s.UserId == h.UserId && s.Date == h.Date)
                    .Select(s => s.HabitScore)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return new HabitListViewModel
        {
            Items = items,
            Search = search,
            Days = days,
            Page = page,
            TotalPages = totalPages
        };
    }

    // ---------------- US-22 : création ----------------
    public async Task<HabitSaveStatus> CreateAsync(string userId, HabitEntryFormViewModel form,
        CancellationToken ct = default)
    {
        var date = form.Date.Date;

        if (await ExistsAsync(userId, date, ct)) return HabitSaveStatus.DuplicateDate;

        db.HabitEntries.Add(new HabitEntry
        {
            UserId = userId,
            Date = date,
            CaffeineLastTime = form.CaffeineLastTime,
            AlcoholDrinks = form.AlcoholDrinks,
            ScreenMinutesBeforeBed = form.ScreenMinutesBeforeBed,
            ExerciseMinutes = form.ExerciseMinutes,
            StressLevel = form.StressLevel,
            NapMinutes = form.NapMinutes,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return HabitSaveStatus.Created;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            if (await ExistsAsync(userId, date, ct)) return HabitSaveStatus.DuplicateDate;
            throw;
        }
    }

    public async Task<HabitEntryFormViewModel?> FindAsync(string userId, int id, CancellationToken ct = default) =>
        await db.HabitEntries.AsNoTracking()
            .Where(h => h.Id == id && h.UserId == userId)  
            .Select(h => new HabitEntryFormViewModel
            {
                Id = h.Id,
                Date = h.Date,
                CaffeineLastTime = h.CaffeineLastTime,
                AlcoholDrinks = h.AlcoholDrinks,
                ScreenMinutesBeforeBed = h.ScreenMinutesBeforeBed,
                ExerciseMinutes = h.ExerciseMinutes,
                StressLevel = h.StressLevel,
                NapMinutes = h.NapMinutes,
                Notes = h.Notes
            })
            .FirstOrDefaultAsync(ct);

    private Task<bool> ExistsAsync(string userId, DateTime date, CancellationToken ct) =>
        db.HabitEntries.AnyAsync(h => h.UserId == userId && h.Date == date, ct);
}
