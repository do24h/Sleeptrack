using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Member.Controllers;

[Area("Member"), Authorize(Roles = AppRoles.User)]
public class MessagesController(
    IMessageService messages,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    private string UserId => User.GetSleeptrackUserId()!;

    [HttpGet("messages")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = localizer["Messages.Title"].Value;
        var fil = await messages.GetThreadAsync(UserId, ct);
        await messages.MarkReadAsync(UserId, readerIsAdmin: false, ct);
        return View(fil);
    }

    [HttpPost("messages"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(string body, CancellationToken ct)
    {
        body = (body ?? string.Empty).Trim();

        if (body.Length == 0)
            return Json(new { ok = false, message = localizer["Messages.Empty"].Value });

        var envoye = await messages.SendAsync(UserId, UserId, fromAdmin: false, body, ct);

        return Json(new { ok = true, id = envoye.Id, body = envoye.Body, sentAt = envoye.CreatedAt.ToString("O") });
    }
}
