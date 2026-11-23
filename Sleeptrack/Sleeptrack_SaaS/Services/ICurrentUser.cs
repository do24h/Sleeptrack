using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;


public interface ICurrentUser
{
    Task<string> GetUserIdAsync(CancellationToken ct = default);
}
public class DemoCurrentUser(AppDbContext db) : ICurrentUser
{
    private const string DemoEmail = "demo@sleeptrack.local";
    private string? _cachedId;

    public async Task<string> GetUserIdAsync(CancellationToken ct = default)
    {
        if (_cachedId is not null) return _cachedId;

        var existing = await db.Users
            .Where(u => u.NormalizedUserName == DemoEmail.ToUpperInvariant())
            .Select(u => u.Id)
            .FirstOrDefaultAsync(ct);
        if (existing is not null) return _cachedId = existing;

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = DemoEmail,
            NormalizedUserName = DemoEmail.ToUpperInvariant(),
            Email = DemoEmail,
            NormalizedEmail = DemoEmail.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            ConcurrencyStamp = Guid.NewGuid().ToString(),
            DateOfBirth = new DateTime(2000, 1, 1),
            Timezone = "America/Toronto",
            TargetSleepHours = 8m
        };
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
            return _cachedId = user.Id;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            var winner = await db.Users
                .Where(u => u.NormalizedUserName == DemoEmail.ToUpperInvariant())
                .Select(u => u.Id)
                .FirstOrDefaultAsync(ct);
            if (winner is null) throw;
            return _cachedId = winner;
        }
    }
}
