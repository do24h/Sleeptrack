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
