using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Components;

public class CreditBalanceViewComponent(ICreditService credits) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.GetSleeptrackUserId();
        if (string.IsNullOrEmpty(userId))
            return View(0);

        try
        {
            var balance = await credits.GetBalanceAsync(userId, HttpContext.RequestAborted);
            return View(balance);
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            // Navigating away or reloading the page cancels the request and its EF query.
            // The response is already being abandoned, so don't surface this expected cancellation.
            return Content(string.Empty);
        }
    }
}
