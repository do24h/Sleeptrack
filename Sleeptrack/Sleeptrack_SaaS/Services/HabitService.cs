using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public class HabitService(AppDbContext db, IUserClock clock, IScoreService scores, ScoreUpdatePublisher scoreUpdates) : IHabitService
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

        var entries = await query.OrderByDescending(habit => habit.Date)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(ct);
        var dates = entries.Select(habit => habit.Date).ToList();
        var bedtimes = await db.SleepEntries.AsNoTracking()
            .Where(night => night.UserId == userId && dates.Contains(night.Date))
            .ToDictionaryAsync(night => night.Date, night => (DateTime?)night.Bedtime, ct);
        var zone = await clock.GetTimeZoneAsync(ct);
        var items = entries.Select(habit => new HabitEntryListItemViewModel
        {
            Id = habit.Id,
            Date = habit.Date,
            CaffeineLastTime = habit.CaffeineLastTime,
            AlcoholDrinks = habit.AlcoholDrinks,
            ScreenMinutesBeforeBed = habit.ScreenMinutesBeforeBed,
            ExerciseMinutes = habit.ExerciseMinutes,
            StressLevel = habit.StressLevel,
            NapMinutes = habit.NapMinutes,
            HabitScore = HabitScoring.Calculate(habit, bedtimes.GetValueOrDefault(habit.Date), zone)
        }).ToList();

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
    public async Task<(HabitSaveStatus Status, int? Id)> CreateAsync(string userId, HabitEntryFormViewModel form,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var date = form.Date.Date;

        if (await ExistsAsync(userId, date, ct)) return (HabitSaveStatus.DuplicateDate, null);

        var habit = new HabitEntry
        {
            UserId = userId,
            Date = date,
            CaffeineLastTime = form.CaffeineLastTime,
            // Les quatre champs sont nullables côté formulaire pour que [Required]
            // puisse se déclencher sur un champ vide. En base ils restent des int :
            // une fois la validation passée, ils ont forcément une valeur.
            AlcoholDrinks = form.AlcoholDrinks ?? 0,
            ScreenMinutesBeforeBed = form.ScreenMinutesBeforeBed ?? 0,
            ExerciseMinutes = form.ExerciseMinutes ?? 0,
            StressLevel = form.StressLevel,
            NapMinutes = form.NapMinutes ?? 0,
            Notes = string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim()
        };

        db.HabitEntries.Add(habit);
        var zone = await clock.GetTimeZoneAsync(ct);
        await scores.RecalculateHabitScoreAsync(userId, date, habit, zone, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await scoreUpdates.PublishHabitAsync(userId, date, null, zone);
            return (HabitSaveStatus.Created, habit.Id);
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            if (await ExistsAsync(userId, date, ct)) return (HabitSaveStatus.DuplicateDate, null);
            throw;
        }
    }

    public async Task<HabitEntryFormViewModel?> FindAsync(string userId, int id, CancellationToken ct = default)
    {
        var result = await db.HabitEntries.AsNoTracking()
            .Where(habit => habit.Id == id && habit.UserId == userId)
            .Select(habit => new
            {
                Entry = habit,
                Bedtime = db.SleepEntries
                    .Where(night => night.UserId == habit.UserId && night.Date == habit.Date)
                    .Select(night => (DateTime?)night.Bedtime)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);
        if (result is null)
            return null;

        var entry = result.Entry;
        var zone = await clock.GetTimeZoneAsync(ct);
        return new HabitEntryFormViewModel
        {
            Id = entry.Id,
            Date = entry.Date,
            CaffeineLastTime = entry.CaffeineLastTime,
            AlcoholDrinks = entry.AlcoholDrinks,
            ScreenMinutesBeforeBed = entry.ScreenMinutesBeforeBed,
            ExerciseMinutes = entry.ExerciseMinutes,
            StressLevel = entry.StressLevel,
            NapMinutes = entry.NapMinutes,
            Notes = entry.Notes,
            HabitScore = HabitScoring.Calculate(entry, result.Bedtime, zone)
        };
    }


    // US-24 - Modification
    public async Task<HabitSaveStatus> UpdateAsync(string userId, int id,
        HabitEntryFormViewModel form, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var entry = await db.HabitEntries
            .FirstOrDefaultAsync(h => h.Id == id && h.UserId == userId, ct);

        if (entry is null)
            return HabitSaveStatus.NotFound;

        var date = form.Date.Date;

        if (await db.HabitEntries.AnyAsync(h =>
            h.UserId == userId && h.Date == date && h.Id != id, ct))
            return HabitSaveStatus.DuplicateDate;

        var previousDate = entry.Date;
        entry.Date = date;
        entry.CaffeineLastTime = form.CaffeineLastTime;
        entry.AlcoholDrinks = form.AlcoholDrinks ?? 0;
        entry.ScreenMinutesBeforeBed = form.ScreenMinutesBeforeBed ?? 0;
        entry.ExerciseMinutes = form.ExerciseMinutes ?? 0;
        entry.StressLevel = form.StressLevel;
        entry.NapMinutes = form.NapMinutes ?? 0;
        entry.Notes = string.IsNullOrWhiteSpace(form.Notes)
            ? null : form.Notes.Trim();

        var zone = await clock.GetTimeZoneAsync(ct);
        if (previousDate != date)
            await scores.RecalculateHabitScoreAsync(userId, previousDate, null, zone, ct);
        await scores.RecalculateHabitScoreAsync(userId, date, entry, zone, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await scoreUpdates.PublishHabitAsync(userId, date, previousDate, zone);
            return HabitSaveStatus.Updated;
        }
        catch (DbUpdateConcurrencyException)
        {
            return HabitSaveStatus.NotFound;
        }
        catch (DbUpdateException)
        {
            if (await db.HabitEntries.AnyAsync(h =>
                h.UserId == userId && h.Date == date && h.Id != id, ct))
                return HabitSaveStatus.DuplicateDate;
            throw;
        }
    }

    // US-24 - Suppression
    public async Task<bool> DeleteAsync(string userId, int id,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var entry = await db.HabitEntries
            .FirstOrDefaultAsync(h => h.Id == id && h.UserId == userId, ct);

        if (entry is null)
            return false;

        db.HabitEntries.Remove(entry);
        var zone = await clock.GetTimeZoneAsync(ct);
        await scores.RecalculateHabitScoreAsync(userId, entry.Date, null, zone, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await scoreUpdates.PublishHabitAsync(userId, entry.Date, null, zone);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private Task<bool> ExistsAsync(string userId, DateTime date, CancellationToken ct) =>
        db.HabitEntries.AnyAsync(h => h.UserId == userId && h.Date == date, ct);
}
