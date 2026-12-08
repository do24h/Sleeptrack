using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Components;

public class UnreadMessagesViewComponent(IMessageService messages) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.GetSleeptrackUserId();
        if (string.IsNullOrEmpty(userId)) return View(0);

        try
        {
            var estAdmin = UserClaimsPrincipal.IsInRole(AppRoles.Administrator);
            var compte = estAdmin
                ? await messages.CountUnreadForAdminAsync(HttpContext.RequestAborted)
                : await messages.CountUnreadAsync(userId, readerIsAdmin: false, HttpContext.RequestAborted);

            return View(compte);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return Content(string.Empty);
        }
    }
}
