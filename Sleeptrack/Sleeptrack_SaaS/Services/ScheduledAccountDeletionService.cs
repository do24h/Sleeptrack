using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public sealed class ScheduledAccountDeletionService(IServiceScopeFactory scopeFactory,
    ILogger<ScheduledAccountDeletionService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeleteDueAccountsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                logger.LogError(error, "Failed while processing scheduled account deletions.");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task DeleteDueAccountsAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var now = DateTime.UtcNow;
        var dueIds = await db.Users.AsNoTracking()
            .Where(user => user.DeletionScheduledAtUtc != null && user.DeletionScheduledAtUtc <= now)
            .Select(user => user.Id)
            .ToListAsync(ct);

        foreach (var id in dueIds)
        {
            var account = await users.FindByIdAsync(id);
            if (account is null) continue;

            var result = await users.DeleteAsync(account);
            if (!result.Succeeded)
                logger.LogError("Scheduled deletion failed for account {UserId}: {Errors}", id,
                    string.Join("; ", result.Errors.Select(error => error.Code)));
            else
                logger.LogInformation("Scheduled account deletion completed for account {UserId}.", id);
        }
    }
}
