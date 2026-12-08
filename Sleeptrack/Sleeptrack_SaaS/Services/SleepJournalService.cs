using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;

public sealed class SleepJournalService(AppDbContext db, IUserClock clock, IScoreService scores,
    ScoreUpdatePublisher updates)
{
    public async Task<SleepSaveResult> SaveAsync(string userId, int? id, SleepEntryFormViewModel form,
        CancellationToken ct)
    {
        var zone = await clock.GetTimeZoneAsync(ct);
        var today = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;
        var date = DateTime.SpecifyKind(form.Date!.Value.Date, DateTimeKind.Unspecified);
        if (date > today)
            return Error(nameof(form.Date), "Validation.DateFuture");
        if (date < today.AddYears(-5))
            return Error(nameof(form.Date), "Validation.DateTooOld");

        var bed = form.Bedtime!.Value;
        var wake = form.WakeTime!.Value;
        var bedtime = date.AddDays(bed.Hour < 12 ? 1 : 0).Add(bed.ToTimeSpan());
        var wakeTime = bedtime.Date.Add(wake.ToTimeSpan());
        if (wakeTime <= bedtime)
            wakeTime = wakeTime.AddDays(1);

        var errors = new Dictionary<string, string>();
        if (bedtime.Ticks % TimeSpan.TicksPerMinute != 0 || zone.IsInvalidTime(bedtime))
            errors.Add(nameof(form.Bedtime), "Nights.InvalidTime");
        if (wakeTime.Ticks % TimeSpan.TicksPerMinute != 0 || zone.IsInvalidTime(wakeTime))
            errors.Add(nameof(form.WakeTime), "Nights.InvalidTime");
        if (errors.Count != 0)
            return new(Errors: errors);
        if (SleepScoring.MinutesInBed(bedtime, wakeTime, zone) is < 60 or > 960)
            return Error(nameof(form.WakeTime), "Nights.InvalidDuration");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var nights = db.SleepEntries.Where(night => night.UserId == userId);
        var entry = id.HasValue
            ? await nights.SingleOrDefaultAsync(night => night.Id == id, ct)
            : new SleepEntry { UserId = userId };
        if (entry is null)
            return new();
        if (await nights.AnyAsync(night => night.Date == date && night.Id != entry.Id, ct))
            return DuplicateDate();

        var previousDate = id.HasValue ? entry.Date : (DateTime?)null;
        entry.Date = date;
        entry.Bedtime = bedtime;
        entry.WakeTime = wakeTime;
        entry.SleepOnsetMinutes = form.SleepOnsetMinutes ?? 0;
        entry.Awakenings = form.Awakenings ?? 0;
        entry.QualityRating = form.QualityRating!.Value;
        entry.RefreshmentRating = form.RefreshmentRating!.Value;
        entry.Notes = form.Notes;
        if (!id.HasValue)
            db.SleepEntries.Add(entry);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }
            or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return DuplicateDate();
        }

        await scores.RecalculateAsync(userId, date, previousDate, zone, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await updates.PublishNightAsync(userId, date, previousDate, zone);
        return new(Entry: entry);
    }

    public async Task<bool> DeleteAsync(string userId, int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(userId, ct);
        var entry = await db.SleepEntries.SingleOrDefaultAsync(item => item.UserId == userId && item.Id == id, ct);
        if (entry is null)
            return false;

        db.SleepEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
        var zone = await clock.GetTimeZoneAsync(ct);
        await scores.RecalculateAsync(userId, entry.Date, null, zone, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await updates.PublishNightAsync(userId, entry.Date, null, zone);
        return true;
    }

    private static SleepSaveResult Error(string field, string resource) =>
        new(Errors: new Dictionary<string, string> { [field] = resource });

    private static SleepSaveResult DuplicateDate() => new(DuplicateDate: true);
}

public sealed record SleepSaveResult(SleepEntry? Entry = null, IReadOnlyDictionary<string, string>? Errors = null,
    bool DuplicateDate = false);
