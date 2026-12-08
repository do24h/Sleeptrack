using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sleeptrack_SaaS.Hubs;

[Authorize]
public sealed class MessagingHub : Hub<IMessagingClient>
{
    public const string AdminGroup = "administration";

    public override async Task OnConnectedAsync()
    {
        if (Context.User?.IsInRole(AppRoles.Administrator) == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminGroup);

        await base.OnConnectedAsync();
    }
}

public interface IMessagingClient
{
    Task MessageReceived(MessagePush message);
}

public sealed record MessagePush(
    int Id,
    string MemberUserId,
    string MemberName,
    bool FromAdmin,
    string Body,
    string SentAtUtc);
