using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Dtos;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Controllers.Api;

[ApiController]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = AppRoles.User)]
[Route("api")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class JournalController(AppDbContext db, SleepJournalService sleep, IHabitService habits,
    IUserClock clock, IStringLocalizer<SharedResource> localizer) : ControllerBase
{
    private string UserId => User.GetSleeptrackUserId()!;

    private IQueryable<SleepEntry> Nights => db.SleepEntries.AsNoTracking().Where(entry => entry.UserId == UserId);
    private IQueryable<HabitEntry> Habits => db.HabitEntries.AsNoTracking().Where(entry => entry.UserId == UserId);
    private IQueryable<SleepScore> Scores => db.SleepScores.AsNoTracking().Where(score => score.UserId == UserId);

    private static readonly Expression<Func<SleepEntry, SleepEntryDto>> ToSleepDto =
        entry => new SleepEntryDto(entry.Id, entry.Date, entry.Bedtime, entry.WakeTime,
            entry.SleepOnsetMinutes, entry.Awakenings, entry.QualityRating, entry.RefreshmentRating, entry.Notes);

    private static readonly Expression<Func<HabitEntry, HabitEntryDto>> ToHabitDto =
        entry => new HabitEntryDto(entry.Id, entry.Date, entry.CaffeineLastTime, entry.AlcoholDrinks,
            entry.ScreenMinutesBeforeBed, entry.ExerciseMinutes, entry.StressLevel, entry.NapMinutes, entry.Notes);

    private static readonly Expression<Func<SleepScore, SleepScoreDto>> ToScoreDto =
        score => new SleepScoreDto(score.Date, score.DurationScore, score.QualityScore,
            score.RoutineScore, score.TotalScore, score.HabitScore);

    [HttpGet("antiforgery")]
    public ActionResult<ApiAntiforgeryToken> GetAntiforgeryToken([FromServices] IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return new ApiAntiforgeryToken(tokens.HeaderName!, tokens.RequestToken!);
    }

    [HttpGet("sleep")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<SleepEntryDto>>> ListSleep(CancellationToken ct,
        [Range(0, int.MaxValue, ErrorMessage = "Validation.NumberRange")] int offset = 0,
        [Range(1, 100, ErrorMessage = "Validation.NumberRange")] int limit = 30) =>
        await Nights.OrderByDescending(entry => entry.Date).Skip(offset).Take(limit).Select(ToSleepDto).ToListAsync(ct);

    [HttpGet("sleep/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SleepEntryDto>> GetSleep(int id, CancellationToken ct)
    {
        var entry = await Nights.Where(item => item.Id == id).Select(ToSleepDto).SingleOrDefaultAsync(ct);
        return entry is null ? NotFound() : entry;
    }

    [HttpPost("sleep")]
    [ProducesResponseType<SleepEntryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<SleepEntryDto>> CreateSleep(SleepEntryFormViewModel form, CancellationToken ct) =>
        SaveSleepAsync(null, form, ct);

    [HttpPut("sleep/{id:int}")]
    [ProducesResponseType<SleepEntryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<ActionResult<SleepEntryDto>> UpdateSleep(int id, SleepEntryFormViewModel form, CancellationToken ct) =>
        SaveSleepAsync(id, form, ct);

    [HttpDelete("sleep/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSleep(int id, CancellationToken ct) =>
        await sleep.DeleteAsync(UserId, id, ct) ? NoContent() : NotFound();

    [HttpGet("habits")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<HabitEntryDto>>> ListHabits(CancellationToken ct,
        [Range(0, int.MaxValue, ErrorMessage = "Validation.NumberRange")] int offset = 0,
        [Range(1, 100, ErrorMessage = "Validation.NumberRange")] int limit = 30) =>
        await Habits.OrderByDescending(entry => entry.Date).Skip(offset).Take(limit).Select(ToHabitDto).ToListAsync(ct);

    [HttpGet("habits/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HabitEntryDto>> GetHabit(int id, CancellationToken ct)
    {
        var entry = await Habits.Where(item => item.Id == id).Select(ToHabitDto).SingleOrDefaultAsync(ct);
        return entry is null ? NotFound() : entry;
    }

    [HttpPost("habits")]
    [ProducesResponseType<HabitEntryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HabitEntryDto>> CreateHabit(HabitEntryFormViewModel form, CancellationToken ct)
    {
        if (!await ValidateHabitAsync(form, ct))
            return ValidationProblem(ModelState);

        var (status, id) = await habits.CreateAsync(UserId, form, ct);
        if (status == HabitSaveStatus.DuplicateDate)
            return Duplicate("Validation.DuplicateDate");

        var entry = HabitDto(id!.Value, form);
        return CreatedAtAction(nameof(GetHabit), new { entry.Id }, entry);
    }

    [HttpPut("habits/{id:int}")]
    [ProducesResponseType<HabitEntryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HabitEntryDto>> UpdateHabit(int id, HabitEntryFormViewModel form, CancellationToken ct)
    {
        if (!await ValidateHabitAsync(form, ct))
            return ValidationProblem(ModelState);

        return await habits.UpdateAsync(UserId, id, form, ct) switch
        {
            HabitSaveStatus.NotFound => NotFound(),
            HabitSaveStatus.DuplicateDate => Duplicate("Validation.DuplicateDate"),
            _ => HabitDto(id, form)
        };
    }

    [HttpDelete("habits/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteHabit(int id, CancellationToken ct) =>
        await habits.DeleteAsync(UserId, id, ct) ? NoContent() : NotFound();

    [HttpGet("scores")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<SleepScoreDto>>> ListScores(CancellationToken ct,
        [Range(0, int.MaxValue, ErrorMessage = "Validation.NumberRange")] int offset = 0,
        [Range(1, 100, ErrorMessage = "Validation.NumberRange")] int limit = 30) =>
        await Scores.OrderByDescending(score => score.Date).Skip(offset).Take(limit).Select(ToScoreDto).ToListAsync(ct);

    [HttpGet("scores/{date}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SleepScoreDto>> GetScore(DateOnly date, CancellationToken ct)
    {
        var day = date.ToDateTime(TimeOnly.MinValue);
        var score = await Scores.Where(item => item.Date == day).Select(ToScoreDto).SingleOrDefaultAsync(ct);
        return score is null ? NotFound() : score;
    }

    private async Task<ActionResult<SleepEntryDto>> SaveSleepAsync(int? id, SleepEntryFormViewModel form,
        CancellationToken ct)
    {
        var result = await sleep.SaveAsync(UserId, id, form, ct);
        if (result.DuplicateDate)
            return Duplicate("Nights.DuplicateDate");
        if (result.Errors is not null)
        {
            foreach (var (field, resource) in result.Errors)
                ModelState.AddModelError(field, localizer[resource]);
            return ValidationProblem(ModelState);
        }

        if (result.Entry is not { } entry)
            return NotFound();

        var dto = new SleepEntryDto(entry.Id, entry.Date, entry.Bedtime, entry.WakeTime,
            entry.SleepOnsetMinutes, entry.Awakenings, entry.QualityRating, entry.RefreshmentRating, entry.Notes);
        return id.HasValue ? dto : CreatedAtAction(nameof(GetSleep), new { dto.Id }, dto);
    }

    private async Task<bool> ValidateHabitAsync(HabitEntryFormViewModel form, CancellationToken ct)
    {
        var today = await clock.TodayAsync(ct);
        foreach (var (field, resource) in form.GetJournalErrors(today))
            ModelState.AddModelError(field, localizer[resource]);

        return ModelState.IsValid;
    }

    private ObjectResult Duplicate(string resource) =>
        Problem(statusCode: StatusCodes.Status409Conflict, detail: localizer[resource]);

    // Les quatre champs chiffrés du formulaire sont nullables depuis la correction,
    // pour que [Required] puisse se déclencher sur un champ vide. Le DTO, lui, expose
    // des int : ce code ne s'exécute qu'une fois la validation passée, donc les
    // valeurs sont là.
    private static HabitEntryDto HabitDto(int id, HabitEntryFormViewModel form) =>
        new(id, form.Date.Date, form.CaffeineLastTime, form.AlcoholDrinks ?? 0,
            form.ScreenMinutesBeforeBed ?? 0, form.ExerciseMinutes ?? 0, form.StressLevel,
            form.NapMinutes ?? 0,
            string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim());
}
