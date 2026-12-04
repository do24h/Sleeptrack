using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Services;
public interface ICreditService
{
    Task<int> GetBalanceAsync(string userId, CancellationToken ct = default);

    Task<BuyCreditsViewModel> GetMemberPageAsync(string userId, CancellationToken ct = default);

    Task<AdminCreditsViewModel> GetAdminPageAsync(int page = 1, CancellationToken ct = default);

    // ---------------- US-44 : cycle de vie d'une commande ----------------

    /// <summary>Crée la commande au statut Pending et fige la devise du moment.</summary>
    Task<Order> StartPurchaseAsync(string userId, CancellationToken ct = default);

    /// <summary>Lit une commande du membre. Renvoie null si elle ne lui appartient pas.</summary>
    Task<Order?> GetOrderAsync(string userId, int orderId, CancellationToken ct = default);

    /// <summary>Marque la commande payée et accorde les crédits. Idempotent.</summary>
    Task<Order?> ConfirmPurchaseAsync(string userId, int orderId, string? sessionId = null,
        CancellationToken ct = default);

    /// <summary>Marque la commande annulée. Sans effet si elle est déjà payée.</summary>
    Task<Order?> CancelPurchaseAsync(string userId, int orderId, CancellationToken ct = default);
}

public class CreditService(AppDbContext db) : ICreditService
{
    public const int PageSize = 20;

    public async Task<int> GetBalanceAsync(string userId, CancellationToken ct = default) =>
        await db.CreditTransactions.AsNoTracking()
            .Where(transaction => transaction.UserId == userId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Select(transaction => (int?)transaction.Balance)
            .FirstOrDefaultAsync(ct) ?? 0;

    public async Task<BuyCreditsViewModel> GetMemberPageAsync(string userId, CancellationToken ct = default)
    {
        var transactions = await db.CreditTransactions.AsNoTracking()
            .Where(transaction => transaction.UserId == userId)
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Take(PageSize)
            .Select(transaction => new TransactionItemViewModel
            {
                CreatedAt = transaction.CreatedAt,
                Type = transaction.Type,
                Amount = transaction.Amount,
                Balance = transaction.Balance
            })
            .ToListAsync(ct);

        var purchases = await db.Orders.AsNoTracking()
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Take(PageSize)
            .Select(order => new PurchaseRow(
                DateOnly.FromDateTime(order.CreatedAt),
                order.CreditsGranted,
                order.Amount,
                order.Currency,
                order.Status))
            .ToListAsync(ct);

        // US-42 — le prix proposé est celui de la langue affichée. Les achats déjà
        // faits gardent la devise enregistrée dans leur commande.
        var devise = Currencies.Current;

        return new BuyCreditsViewModel
        {
            Balance = transactions.Count > 0 ? transactions[0].Balance : 0,
            Price = devise.PackPrice,
            Currency = devise.Code,
            Transactions = transactions,
            Purchases = purchases
        };
    }

    public async Task<AdminCreditsViewModel> GetAdminPageAsync(int page = 1, CancellationToken ct = default)
    {
        var transactions = db.CreditTransactions.AsNoTracking();
        var orders = db.Orders.AsNoTracking();

        var awarded = await transactions
            .Where(transaction => transaction.Type == CreditTransactionType.FreeGrant)
            .SumAsync(transaction => (int?)transaction.Amount, ct) ?? 0;

        var purchased = await transactions
            .Where(transaction => transaction.Type == CreditTransactionType.Purchase)
            .SumAsync(transaction => (int?)transaction.Amount, ct) ?? 0;

        var spent = await transactions
            .Where(transaction => transaction.Type == CreditTransactionType.Spend)
            .SumAsync(transaction => (int?)transaction.Amount, ct) ?? 0;

        // US-42 — additionner des yens et des euros ne veut rien dire : on groupe.
        var revenue = await orders
            .Where(order => order.Status == OrderStatus.Paid)
            .GroupBy(order => order.Currency)
            .OrderBy(group => group.Key)
            .Select(group => new AdminRevenue(group.Key, group.Sum(order => order.Amount)))
            .ToListAsync(ct);

        var paidOrders = await orders.CountAsync(order => order.Status == OrderStatus.Paid, ct);
        var pendingOrders = await orders.CountAsync(order => order.Status == OrderStatus.Pending, ct);

        var count = await transactions.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var rows = await transactions
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(transaction => new
            {
                transaction.Id,
                Email = transaction.User!.Email,
                transaction.Type,
                transaction.Amount,
                transaction.Balance,
                transaction.ReferenceId,
                transaction.CreatedAt
            })
            .ToListAsync(ct);

        var orderRows = await orders
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.Id)
            .Take(PageSize)
            .Select(order => new OrderRow(
                order.Id,
                order.User!.Email ?? string.Empty,
                order.Amount,
                order.Currency,
                order.Status,
                order.CreditsGranted,
                order.StripeSessionId,
                order.CreatedAt))
            .ToListAsync(ct);

        return new AdminCreditsViewModel
        {
            Page = page,
            TotalPages = totalPages,
            CreditsAwarded = awarded,
            CreditsPurchased = purchased,
            CreditsSpent = Math.Abs(spent),
            Revenue = revenue,
            PaidOrders = paidOrders,
            PendingOrders = pendingOrders,
            Transactions = rows
                .Select(row => new CreditRow(row.Id, row.Email ?? string.Empty, row.Type, row.Amount,
                    row.Balance, Reference(row.Type, row.ReferenceId), row.CreatedAt))
                .ToList(),
            Orders = orderRows
        };
    }
    // ---------------- US-44 : cycle de vie d'une commande ----------------
    //
    // Les écrans d'achat lisaient jusqu'ici des objets fabriqués dans PreviewData.
    // La commande est maintenant une vraie ligne en base, créée avant le paiement
    // et mise à jour après. L'US-43 n'aura qu'à remplacer l'écran simulé par une
    // session Stripe : la commande existe déjà, son identifiant circule, et c'est
    // ConfirmPurchaseAsync qui sera appelée par le retour de Stripe.

    public async Task<Order> StartPurchaseAsync(string userId, CancellationToken ct = default)
    {
        // US-42 — la devise est figée ici, au moment de l'achat. Si le membre change
        // de langue ensuite, sa commande reste dans la devise où il a payé.
        var devise = Currencies.Current;

        var order = new Order
        {
            UserId = userId,
            Amount = devise.PackPrice,
            Currency = devise.Code,
            Status = OrderStatus.Pending,
            CreditsGranted = 0,
            // Préfixe « sim_ » : tant que Stripe n'est pas branché, on voit d'un
            // coup d'œil dans /admin/credits quelles commandes sont simulées.
            StripeSessionId = $"sim_{Guid.NewGuid():N}",
            CreatedAt = DateTime.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    public async Task<Order?> GetOrderAsync(string userId, int orderId, CancellationToken ct = default) =>
        await db.Orders.AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == orderId && order.UserId == userId, ct);

    public async Task<Order?> ConfirmPurchaseAsync(string userId, int orderId, string? sessionId = null,
        CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        // Même verrou que la génération d'un rapport : deux opérations de crédits
        // du même membre ne peuvent pas s'exécuter en parallèle.
        await db.LockSleepJournalAsync(userId, ct);

        var order = await db.Orders
            .SingleOrDefaultAsync(item => item.Id == orderId && item.UserId == userId, ct);
        if (order is null) return null;

        // Idempotence. Seule une commande en attente accorde des crédits : un
        // double clic, un rechargement de la page de retour ou, demain, un second
        // webhook Stripe retombent ici et ressortent sans rien ajouter.
        if (order.Status != OrderStatus.Pending)
        {
            await transaction.CommitAsync(ct);
            return order;
        }

        var balance = await GetBalanceAsync(userId, ct);

        order.Status = OrderStatus.Paid;
        order.CreditsGranted = SleeptrackRules.CreditPackSize;
        if (!string.IsNullOrWhiteSpace(sessionId)) order.StripeSessionId = sessionId;
        await db.SaveChangesAsync(ct);

        db.CreditTransactions.Add(new CreditTransaction
        {
            UserId = userId,
            Type = CreditTransactionType.Purchase,
            Amount = order.CreditsGranted,
            Balance = balance + order.CreditsGranted,
            ReferenceId = order.Id,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return order;
    }

    public async Task<Order?> CancelPurchaseAsync(string userId, int orderId, CancellationToken ct = default)
    {
        var order = await db.Orders
            .SingleOrDefaultAsync(item => item.Id == orderId && item.UserId == userId, ct);
        if (order is null) return null;

        // Une commande déjà payée ne s'annule pas ici : le remboursement n'est pas
        // au programme, et réécrire le statut ferait disparaître de l'historique des
        // crédits qui ont bel et bien été accordés.
        if (order.Status == OrderStatus.Pending)
        {
            order.Status = OrderStatus.Canceled;
            await db.SaveChangesAsync(ct);
        }

        return order;
    }

    private static string? Reference(CreditTransactionType type, int? referenceId) =>
        referenceId is null
            ? null
            : type switch
            {
                CreditTransactionType.Spend => $"Rapport #{referenceId}",
                CreditTransactionType.Purchase => $"Order #{referenceId}",
                _ => referenceId.Value.ToString()
            };
}
