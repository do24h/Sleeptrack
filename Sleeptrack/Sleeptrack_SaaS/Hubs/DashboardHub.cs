using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;

namespace Sleeptrack_SaaS.Hubs;

[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = AppRoles.User)]
public sealed class DashboardHub : Hub<IDashboardClient>
{
}

public interface IDashboardClient
{
    Task ScoresUpdated(IReadOnlyList<ScoreUpdate> scores);
}

public sealed record ScoreUpdate(DateOnly Date, decimal? DurationScore, decimal? QualityScore,
    decimal? RoutineScore, decimal? TotalScore, decimal? HabitScore);
