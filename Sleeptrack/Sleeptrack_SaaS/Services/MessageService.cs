using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Hubs;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Services;

public sealed record MessageView(int Id, bool FromAdmin, string Body, DateTime CreatedAt, bool Read);

public sealed record ThreadSummary(string MemberUserId, string MemberName, string? Preview,
    DateTime? LastAt, int UnreadForAdmin);

public interface IMessageService
{
    Task<IReadOnlyList<MessageView>> GetThreadAsync(string memberUserId, CancellationToken ct = default);

    Task<IReadOnlyList<ThreadSummary>> GetThreadsAsync(CancellationToken ct = default);

    Task<MessageView> SendAsync(string memberUserId, string authorUserId, bool fromAdmin,
        string body, CancellationToken ct = default);

    Task MarkReadAsync(string memberUserId, bool readerIsAdmin, CancellationToken ct = default);

    Task<int> CountUnreadAsync(string memberUserId, bool readerIsAdmin, CancellationToken ct = default);

    Task<int> CountUnreadForAdminAsync(CancellationToken ct = default);
}

public sealed class MessageService(
    AppDbContext db,
    IHubContext<MessagingHub, IMessagingClient> hub,
    ILogger<MessageService> logger) : IMessageService
{
    public const int MaxBody = 2000;

    public async Task<IReadOnlyList<MessageView>> GetThreadAsync(string memberUserId,
        CancellationToken ct = default) =>
        await db.Messages.AsNoTracking()
            .Where(m => m.MemberUserId == memberUserId)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .Select(m => new MessageView(m.Id, m.FromAdmin, m.Body, m.CreatedAt, m.ReadAt != null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ThreadSummary>> GetThreadsAsync(CancellationToken ct = default)
    {
        var fils = await db.Messages.AsNoTracking()
            .GroupBy(m => m.MemberUserId)
            .Select(g => new
            {
                MemberUserId = g.Key,
                LastAt = (DateTime?)g.Max(m => m.CreatedAt),
                UnreadForAdmin = g.Count(m => !m.FromAdmin && m.ReadAt == null)
            })
            .ToListAsync(ct);

        if (fils.Count == 0) return [];

        var ids = fils.Select(f => f.MemberUserId).ToList();

        var noms = await db.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.Email, u.UserName })
            .ToDictionaryAsync(u => u.Id, u => u.Email ?? u.UserName ?? u.Id, ct);

        var derniers = await db.Messages.AsNoTracking()
            .Where(m => ids.Contains(m.MemberUserId))
            .GroupBy(m => m.MemberUserId)
            .Select(g => new
            {
                MemberUserId = g.Key,
                Body = g.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
                    .Select(m => m.Body).First()
            })
            .ToDictionaryAsync(x => x.MemberUserId, x => x.Body, ct);

        return fils
            .OrderByDescending(f => f.LastAt)
            .Select(f => new ThreadSummary(
                f.MemberUserId,
                noms.GetValueOrDefault(f.MemberUserId, f.MemberUserId),
                derniers.GetValueOrDefault(f.MemberUserId),
                f.LastAt,
                f.UnreadForAdmin))
            .ToList();
    }

    public async Task<MessageView> SendAsync(string memberUserId, string authorUserId, bool fromAdmin,
        string body, CancellationToken ct = default)
    {
        body = body.Trim();
        if (body.Length > MaxBody) body = body[..MaxBody];

        var message = new Message
        {
            MemberUserId = memberUserId,
            AuthorUserId = authorUserId,
            FromAdmin = fromAdmin,
            Body = body,
            CreatedAt = DateTime.UtcNow
        };

        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        var nom = await db.Users.AsNoTracking()
            .Where(u => u.Id == memberUserId)
            .Select(u => u.Email ?? u.UserName)
            .FirstOrDefaultAsync(ct) ?? memberUserId;

        var push = new MessagePush(message.Id, memberUserId, nom, fromAdmin, message.Body,
            message.CreatedAt.ToString("O"));

        try
        {
            if (fromAdmin)
                await hub.Clients.User(memberUserId).MessageReceived(push);
            else
                await hub.Clients.Group(MessagingHub.AdminGroup).MessageReceived(push);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "La diffusion SignalR du message {Id} a échoué.", message.Id);
        }

        return new MessageView(message.Id, message.FromAdmin, message.Body, message.CreatedAt, false);
    }

    public async Task MarkReadAsync(string memberUserId, bool readerIsAdmin, CancellationToken ct = default)
    {
        await db.Messages
            .Where(m => m.MemberUserId == memberUserId && m.ReadAt == null && m.FromAdmin != readerIsAdmin)
            .ExecuteUpdateAsync(set => set.SetProperty(m => m.ReadAt, DateTime.UtcNow), ct);
    }

    public Task<int> CountUnreadAsync(string memberUserId, bool readerIsAdmin, CancellationToken ct = default) =>
        db.Messages.CountAsync(m => m.MemberUserId == memberUserId && m.ReadAt == null
            && m.FromAdmin != readerIsAdmin, ct);

    public Task<int> CountUnreadForAdminAsync(CancellationToken ct = default) =>
        db.Messages.CountAsync(m => !m.FromAdmin && m.ReadAt == null, ct);
}
