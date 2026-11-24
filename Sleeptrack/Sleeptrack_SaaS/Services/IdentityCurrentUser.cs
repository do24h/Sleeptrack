using System.Security.Claims;

namespace Sleeptrack_SaaS.Services;

public class IdentityCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Task<string> GetUserIdAsync(CancellationToken ct = default)
    {
        var id = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id))
            throw new InvalidOperationException("Aucun utilisateur connecté : ce contrôleur doit porter [Authorize].");
        return Task.FromResult(id);
    }
}
