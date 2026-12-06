using Microsoft.AspNetCore.Mvc;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Components;

public class CreditBalanceViewComponent(ICreditService credits) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.GetSleeptrackUserId();
        var balance = string.IsNullOrEmpty(userId) ? 0 : await credits.GetBalanceAsync(userId, HttpContext.RequestAborted);
        return View(balance);
    }
}
