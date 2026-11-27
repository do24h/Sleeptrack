using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public class HabitService(AppDbContext db, IUserClock clock) : IHabitService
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
    public async Task<HabitSaveStatus> CreateAsync(string userId, HabitEntryFormViewModel form,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var date = form.Date.Date;

        if (await ExistsAsync(userId, date, ct)) return HabitSaveStatus.DuplicateDate;

        var habit = new HabitEntry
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
        };

        db.HabitEntries.Add(habit);
        await UpdateHabitScoreAsync(userId, date, habit, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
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
                Notes = h.Notes,
                HabitScore = db.SleepScores
                    .Where(s => s.UserId == h.UserId && s.Date == h.Date)
                    .Select(s => s.HabitScore)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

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
        entry.AlcoholDrinks = form.AlcoholDrinks;
        entry.ScreenMinutesBeforeBed = form.ScreenMinutesBeforeBed;
        entry.ExerciseMinutes = form.ExerciseMinutes;
        entry.StressLevel = form.StressLevel;
        entry.NapMinutes = form.NapMinutes;
        entry.Notes = string.IsNullOrWhiteSpace(form.Notes)
            ? null : form.Notes.Trim();

        if (previousDate != date) await UpdateHabitScoreAsync(userId, previousDate, null, ct);
        await UpdateHabitScoreAsync(userId, date, entry, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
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
        await UpdateHabitScoreAsync(userId, entry.Date, null, ct);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    private async Task UpdateHabitScoreAsync(string userId, DateTime date, HabitEntry? habit, CancellationToken ct)
    {
        var score = await db.SleepScores.SingleOrDefaultAsync(item => item.UserId == userId && item.Date == date, ct);
        if (score is null) return;
        if (habit is null)
        {
            score.HabitScore = null;
            return;
        }

        var bedtime = await db.SleepEntries.Where(night => night.UserId == userId && night.Date == date)
            .Select(night => (DateTime?)night.Bedtime).SingleOrDefaultAsync(ct);
        score.HabitScore = HabitScoring.Calculate(habit, bedtime, await clock.GetTimeZoneAsync(ct));
    }

    private Task<bool> ExistsAsync(string userId, DateTime date, CancellationToken ct) =>
        db.HabitEntries.AnyAsync(h => h.UserId == userId && h.Date == date, ct);
}
