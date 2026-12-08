using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator)]
public class MessagesController(
    IMessageService messages,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    private string UserId => User.GetSleeptrackUserId()!;

    [HttpGet("admin/messages")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        ViewData["Title"] = localizer["Messages.AdminTitle"].Value;
        return View(await messages.GetThreadsAsync(ct));
    }

    [HttpGet("admin/messages/{memberUserId}")]
    public async Task<IActionResult> Thread(string memberUserId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(memberUserId)) return NotFound();

        ViewData["Title"] = localizer["Messages.AdminTitle"].Value;
        ViewData["MemberUserId"] = memberUserId;

        var fil = await messages.GetThreadAsync(memberUserId, ct);
        await messages.MarkReadAsync(memberUserId, readerIsAdmin: true, ct);
        return View(fil);
    }

    [HttpPost("admin/messages/{memberUserId}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(string memberUserId, string body, CancellationToken ct)
    {
        body = (body ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(memberUserId))
            return Json(new { ok = false, message = localizer["Messages.Error"].Value });

        if (body.Length == 0)
            return Json(new { ok = false, message = localizer["Messages.Empty"].Value });

        var envoye = await messages.SendAsync(memberUserId, UserId, fromAdmin: true, body, ct);

        return Json(new { ok = true, id = envoye.Id, body = envoye.Body, sentAt = envoye.CreatedAt.ToString("O") });
    }
}
