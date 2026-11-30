using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member")]
[Authorize(Roles = AppRoles.User)]
public class JoursController(
    IHabitService habits,
    ICurrentUser currentUser,
    IUserClock clock,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    private const int MaxYearsInPast = 5;

    [HttpGet("jours")]
    public async Task<IActionResult> Index(string? search, int days = 30, int page = 1, CancellationToken ct = default)
    {
        var userId = await currentUser.GetUserIdAsync(ct);
        var today = await clock.TodayAsync(ct);
        return View(await habits.GetHistoryAsync(userId, search, days, page, today, ct));
    }

    [HttpGet("jours/nouvelle")]
    public async Task<IActionResult> Create(CancellationToken ct = default)
    {
        var today = await clock.TodayAsync(ct);
        ViewData["Today"] = today;
        return View("Form", new HabitEntryFormViewModel { Date = today });
    }

    [HttpPost("jours/nouvelle")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HabitEntryFormViewModel form, CancellationToken ct = default)
    {
        var today = await clock.TodayAsync(ct);
        ViewData["Today"] = today;

        ValidateForm(form, today);
        if (!ModelState.IsValid) return View("Form", form);

        var userId = await currentUser.GetUserIdAsync(ct);
        var status = await habits.CreateAsync(userId, form, ct);

        if (status == HabitSaveStatus.DuplicateDate)
        {
            ModelState.AddModelError(nameof(form.Date), localizer["Validation.DuplicateDate"]);
            return View("Form", form);
        }

        TempData["HabitSaved"] = localizer["Habits.Saved"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("jours/{id:int}/modifier")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = await currentUser.GetUserIdAsync(ct);
        var form = await habits.FindAsync(userId, id, ct);

        if (form is null)
            return NotFound();

        ViewData["Today"] = await clock.TodayAsync(ct);

        return View(form);
    }

    [HttpPost("jours/{id:int}/modifier")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        HabitEntryFormViewModel form, CancellationToken ct)
    {
        var userId = await currentUser.GetUserIdAsync(ct);
        var today = await clock.TodayAsync(ct);

        var existing = await habits.FindAsync(userId, id, ct);
        if (existing is null)
            return NotFound();

        form.Id = id;
        form.HabitScore = existing.HabitScore;
        ViewData["Today"] = today;

        ValidateForm(form, today);

        if (!ModelState.IsValid)
            return View(form);

        var status = await habits.UpdateAsync(userId, id, form, ct);

        if (status == HabitSaveStatus.NotFound)
            return NotFound();

        if (status == HabitSaveStatus.DuplicateDate)
        {
            ModelState.AddModelError(nameof(form.Date),
                localizer["Validation.DuplicateDate"]);

            return View(form);
        }

        TempData["HabitSaved"] = localizer["Habits.Updated"].Value;

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("jours/{id:int}/supprimer")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = await currentUser.GetUserIdAsync(ct);
        var form = await habits.FindAsync(userId, id, ct);

        if (form is null)
            return NotFound();

        return View(form);
    }

    [HttpPost("jours/{id:int}/supprimer")]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        [FromRoute] int id, CancellationToken ct)
    {
        var userId = await currentUser.GetUserIdAsync(ct);

        if (!await habits.DeleteAsync(userId, id, ct))
            return NotFound();

        TempData["HabitSaved"] = localizer["Habits.Deleted"].Value;

        return RedirectToAction(nameof(Index));
    }

    private void ValidateForm(HabitEntryFormViewModel form, DateTime today)
    {
        if (ModelState.GetFieldValidationState(nameof(form.Date)) != ModelValidationState.Invalid)
        {
            if (form.Date == default)
                ModelState.AddModelError(nameof(form.Date), localizer["Validation.DateRequired"]);
            else if (form.Date.Date > today)
                ModelState.AddModelError(nameof(form.Date), localizer["Validation.DateFuture"]);
            else if (form.Date.Date < today.AddYears(-MaxYearsInPast))
                ModelState.AddModelError(nameof(form.Date), localizer["Validation.DateTooOld"]);
        }

        if (form.CaffeineLastTime is TimeSpan time && (time < TimeSpan.Zero || time >= TimeSpan.FromDays(1)))
            ModelState.AddModelError(nameof(form.CaffeineLastTime), localizer["Validation.HabitTime"]);
    }
}
