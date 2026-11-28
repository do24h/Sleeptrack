using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize]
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

        ValidateDate(form.Date, today);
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
    public IActionResult Edit(int id)
    {
        TempData["HabitNotice"] = localizer["Habits.EditComingSoon"].Value;
        return RedirectToAction(nameof(Index));
    }

    private void ValidateDate(DateTime date, DateTime today)
    {
        if (date.Date > today)
            ModelState.AddModelError(nameof(HabitEntryFormViewModel.Date), localizer["Validation.DateFuture"]);
        else if (date.Date < today.AddYears(-MaxYearsInPast))
            ModelState.AddModelError(nameof(HabitEntryFormViewModel.Date), localizer["Validation.DateTooOld"]);
    }
}
