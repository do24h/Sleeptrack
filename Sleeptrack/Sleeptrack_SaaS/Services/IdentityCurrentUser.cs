using System.Security.Claims;

namespace Sleeptrack_SaaS.Services;

public class IdentityCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Task<string> GetUserIdAsync(CancellationToken ct = default)
    {
        var id = accessor.HttpContext?.User.GetSleeptrackUserId();
        if (string.IsNullOrEmpty(id))
            throw new InvalidOperationException("Aucun utilisateur connecté : ce contrôleur doit porter [Authorize].");
        return Task.FromResult(id);
    }
}

public static class SleeptrackClaimsPrincipalExtensions
{
    public static string? GetSleeptrackUserId(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? principal.FindFirstValue("sub");
}
