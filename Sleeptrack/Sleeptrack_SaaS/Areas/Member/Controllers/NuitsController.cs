using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
public class NuitsController(AppDbContext db, IStringLocalizer<SharedResource> localizer) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private IQueryable<SleepEntry> Nights => db.SleepEntries.Where(entry => entry.UserId == UserId);
    private IQueryable<SleepScore> Scores => db.SleepScores.Where(score => score.UserId == UserId);

    [HttpGet("nuits")]
    public async Task<IActionResult> Index(DateTime? date, string? search, CancellationToken ct, int days = 30, int page = 1)
    {
        var zone = await GetZoneAsync(ct);
        var query = date.HasValue ? Nights.Where(entry => entry.Date == date.Value.Date) : Nights;
        if (!HabitService.AllowedDays.Contains(days)) days = 30;
        if (days > 0)
        {
            var start = Today(zone).AddDays(1 - days);
            query = query.Where(entry => entry.Date >= start);
        }

        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            if (DateTime.TryParse(search, out var searchedDate))
                query = query.Where(entry => entry.Date == searchedDate.Date);
            else
                query = query.Where(entry => entry.Notes != null && entry.Notes.Contains(search));
        }

        var count = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)HabitService.PageSize));
        page = Math.Clamp(page, 1, totalPages);
        var rows = await (
            from entry in query.AsNoTracking()
            join score in Scores.AsNoTracking() on entry.Date equals score.Date into matching
            from score in matching.DefaultIfEmpty()
            orderby entry.Date descending
            select new { Entry = entry, Score = score }
        ).Skip((page - 1) * HabitService.PageSize).Take(HabitService.PageSize).ToListAsync(ct);
        return View(new SleepListViewModel(rows.Select(row => Night(row.Entry, row.Score, zone)).ToList(), date, search, days, page, totalPages));
    }

    [HttpGet("nuits/{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var entry = await Nights.AsNoTracking().SingleOrDefaultAsync(night => night.Id == id, ct);
        if (entry is null) return NotFound();
        var score = await Scores.AsNoTracking().SingleOrDefaultAsync(item => item.Date == entry.Date, ct);
        return View(Night(entry, score, await GetZoneAsync(ct)));
    }

    [HttpGet("nuits/nouvelle")]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var zone = await GetZoneAsync(ct);
        var today = Today(zone);
        SetCreateDateBounds(today);
        var yesterday = today.AddDays(-1);
        var alreadyRecorded = await Nights.AnyAsync(entry => entry.Date == yesterday, ct);
        return View(new SleepEntryFormViewModel
        {
            Date = alreadyRecorded ? null : yesterday, SleepOnsetMinutes = 0, Awakenings = 0,
            QualityRating = 7, RefreshmentRating = 7
        });
    }

    [HttpPost("nuits/nouvelle")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(SleepEntryFormViewModel form, CancellationToken ct)
        => SaveAsync(null, form, ct);

    [HttpGet("nuits/{id:int}/modifier")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var entry = await Nights.AsNoTracking().SingleOrDefaultAsync(night => night.Id == id, ct);
        if (entry is null) return NotFound();
        await SetEditScoreAsync(entry.Date, ct);
        return View(new SleepEntryFormViewModel
        {
            Date = entry.Date,
            Bedtime = TimeOnly.FromDateTime(entry.Bedtime),
            WakeTime = TimeOnly.FromDateTime(entry.WakeTime),
            SleepOnsetMinutes = entry.SleepOnsetMinutes,
            Awakenings = entry.Awakenings,
            QualityRating = entry.QualityRating,
            RefreshmentRating = entry.RefreshmentRating,
            Notes = entry.Notes
        });
    }

    [HttpPost("nuits/{id:int}/modifier")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit([FromRoute] int id, SleepEntryFormViewModel form, CancellationToken ct)
        => SaveAsync(id, form, ct);

    [HttpGet("nuits/{id:int}/supprimer")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entry = await Nights.AsNoTracking().SingleOrDefaultAsync(night => night.Id == id, ct);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpPost("nuits/{id:int}/supprimer")]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(UserId, ct);
        var entry = await Nights.SingleOrDefaultAsync(night => night.Id == id, ct);
        if (entry is null) return NotFound();

        db.SleepEntries.Remove(entry);
        await db.SaveChangesAsync(ct);
        await RecalculateAsync(entry.Date, null, await GetZoneAsync(ct), ct);
        await transaction.CommitAsync(ct);
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveAsync(int? id, SleepEntryFormViewModel form, CancellationToken ct)
    {
        var view = id.HasValue ? nameof(Edit) : nameof(Create);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockSleepJournalAsync(UserId, ct);
        var entry = id.HasValue
            ? await Nights.SingleOrDefaultAsync(night => night.Id == id, ct)
            : new SleepEntry { UserId = UserId };
        if (entry is null) return NotFound();
        var zone = await GetZoneAsync(ct);
        var today = Today(zone);
        if (id.HasValue)
            await SetEditScoreAsync(entry.Date, ct);
        else
            SetCreateDateBounds(today);
        if (!ModelState.IsValid) return View(view, form);
        var date = form.Date!.Value.Date;
        if (date > today)
            AddError(nameof(form.Date), "Validation.DateFuture");
        else if (date < today.AddYears(-5))
            AddError(nameof(form.Date), "Validation.DateTooOld");
        if (!ModelState.IsValid) return View(view, form);

        var bed = form.Bedtime!.Value;
        var wake = form.WakeTime!.Value;
        var bedtime = date.AddDays(bed.Hour < 12 ? 1 : 0).Add(bed.ToTimeSpan());
        var wakeTime = bedtime.Date.Add(wake.ToTimeSpan());
        if (wakeTime <= bedtime) wakeTime = wakeTime.AddDays(1);

        if (bedtime.Ticks % TimeSpan.TicksPerMinute != 0 || zone.IsInvalidTime(bedtime))
            AddError(nameof(form.Bedtime), "Nights.InvalidTime");
        if (wakeTime.Ticks % TimeSpan.TicksPerMinute != 0 || zone.IsInvalidTime(wakeTime))
            AddError(nameof(form.WakeTime), "Nights.InvalidTime");
        if (ModelState.IsValid && SleepScoring.MinutesInBed(bedtime, wakeTime, zone) is < 60 or > 960)
            AddError(nameof(form.WakeTime), "Nights.InvalidDuration");

        if (await Nights.AnyAsync(night => night.Date == date && night.Id != entry.Id, ct))
            AddError(nameof(form.Date), "Nights.DuplicateDate");
        if (!ModelState.IsValid) return View(view, form);

        var previousDate = id.HasValue ? entry.Date : (DateTime?)null;
        entry.Date = date;
        entry.Bedtime = bedtime;
        entry.WakeTime = wakeTime;
        entry.SleepOnsetMinutes = form.SleepOnsetMinutes ?? 0;
        entry.Awakenings = form.Awakenings ?? 0;
        entry.QualityRating = form.QualityRating!.Value;
        entry.RefreshmentRating = form.RefreshmentRating!.Value;
        entry.Notes = form.Notes;
        if (!id.HasValue) db.SleepEntries.Add(entry);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            AddError(nameof(form.Date), "Nights.DuplicateDate");
            return View(view, form);
        }

        await RecalculateAsync(date, previousDate, zone, ct);
        await transaction.CommitAsync(ct);
        if (id.HasValue) return RedirectToAction(nameof(Details), new { entry.Id });
        TempData["NightSaved"] = localizer["Nights.Saved"].Value;
        return RedirectToAction(nameof(Index), new { days = 0 });
    }

    private async Task RecalculateAsync(DateTime date, DateTime? previousDate, TimeZoneInfo zone, CancellationToken ct)
    {
        var dates = new[] { date, previousDate ?? date };
        var first = dates.Min();
        var last = dates.Max().AddDays(13);
        var windowStart = first.AddDays(-13);
        var entries = await Nights.AsNoTracking().Where(night => night.Date >= windowStart && night.Date <= last)
            .OrderBy(night => night.Date).ToListAsync(ct);
        var scores = await Scores.Where(score => score.Date >= first && score.Date <= last)
            .ToDictionaryAsync(score => score.Date, ct);
        var target = await db.Users.Where(user => user.Id == UserId).Select(user => user.TargetSleepHours).SingleAsync(ct);

        var habits = await db.HabitEntries.AsNoTracking()
            .Where(habit => habit.UserId == UserId && habit.Date >= first && habit.Date <= last)
            .ToDictionaryAsync(habit => habit.Date, ct);
        foreach (var night in entries.Where(night => dates.Any(day => night.Date >= day && night.Date <= day.AddDays(13))))
        {
            if (!scores.TryGetValue(night.Date, out var score))
            {
                score = new SleepScore { UserId = UserId, Date = night.Date };
                db.SleepScores.Add(score);
            }
            var window = entries.Where(item => item.Date >= night.Date.AddDays(-13) && item.Date <= night.Date).ToList();
            SleepScoring.Update(score, night, window, target, zone);
            score.HabitScore = HabitScoring.Calculate(habits.GetValueOrDefault(night.Date), night.Bedtime, zone);
        }
        var existingDates = entries.Select(night => night.Date).ToHashSet();
        foreach (var day in dates.Distinct())
        {
            if (!existingDates.Contains(day) && scores.TryGetValue(day, out var orphan))
                db.SleepScores.Remove(orphan);
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task<TimeZoneInfo> GetZoneAsync(CancellationToken ct)
    {
        var zoneId = await db.Users.Where(user => user.Id == UserId).Select(user => user.Timezone).SingleAsync(ct);
        return TimeZones.Find(zoneId) ?? TimeZoneInfo.Utc;
    }

    private async Task SetEditScoreAsync(DateTime date, CancellationToken ct)
    {
        ViewData["NightEditScore"] = await Scores.AsNoTracking()
            .SingleOrDefaultAsync(score => score.Date == date, ct);
    }

    private void SetCreateDateBounds(DateTime today)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        ViewData["NightDateMin"] = today.AddYears(-5).ToString("yyyy-MM-dd", culture);
        ViewData["NightDateMax"] = today.ToString("yyyy-MM-dd", culture);
    }

    private static DateTime Today(TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date;

    private void AddError(string field, string key) => ModelState.AddModelError(field, localizer[key]);

    private static SleepNightViewModel Night(SleepEntry entry, SleepScore? score, TimeZoneInfo zone)
    {
        var insufficientData = false;
        if (score is not null)
        {
            using var json = JsonDocument.Parse(score.ComponentsJson);
            insufficientData = json.RootElement.TryGetProperty("routine", out var routine)
                && routine.TryGetProperty("insufficientData", out var flag) && flag.ValueKind == JsonValueKind.True;
        }
        return new SleepNightViewModel(entry, score?.TotalScore, (int)SleepScoring.MinutesAsleep(entry, zone),
            insufficientData, score?.DurationScore, score?.QualityScore, score?.RoutineScore);
    }
}
