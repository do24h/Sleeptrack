using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Administrator)]
public class DashboardController(AppDbContext db) : Controller
{
    [HttpGet("admin")]
    public async Task<IActionResult> Index(CancellationToken ct, int days = 30)
    {
        if (days is not (7 or 30 or 90)) days = 30;
        var now = DateTime.UtcNow;
        var today = now.Date;
        var monthStart = today.AddDays(-29);
        var from = today.AddDays(1 - days);
        var firstReportWeek = today.AddDays(-41);

        var paid = db.Orders.Where(order => order.Status == OrderStatus.Paid);
        var monthlyPaid = paid.Where(order => order.CreatedAt >= monthStart);
        var revenue = await monthlyPaid.GroupBy(order => order.Currency)
            .OrderBy(group => group.Key)
            .Select(group => new AdminRevenue(group.Key, group.Sum(order => order.Amount)))
            .ToListAsync(ct);
        var signupsByDay = await db.Users.Where(user => user.CreatedAt >= from && user.CreatedAt <= now)
            .GroupBy(user => user.CreatedAt.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Date, group => group.Count, ct);
        var reportsByDay = await db.Reports.Where(report => report.CreatedAt >= firstReportWeek)
            .GroupBy(report => report.CreatedAt.Date)
            .Select(group => new { Date = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Date, group => group.Count, ct);
        var registrationSeries = Enumerable.Range(0, days)
            .Select(offset => from.AddDays(offset))
            .Select(date => new AdminCountPoint(date, signupsByDay.GetValueOrDefault(date))).ToList();
        var reportSeries = Enumerable.Range(0, 6)
            .Select(offset => firstReportWeek.AddDays(offset * 7))
            .Select(week => new AdminCountPoint(week, Enumerable.Range(0, 7)
                .Sum(offset => reportsByDay.GetValueOrDefault(week.AddDays(offset))))).ToList();

        var articles = await db.ArticleViews.Where(view => view.ViewedAt >= from && view.ViewedAt <= now && view.Article != null)
            .GroupBy(view => new { view.ArticleId, view.Article!.Title })
            .Select(group => new { group.Key.Title, Reads = group.Count(),
                Unique = group.Select(view => view.VisitorHash).Distinct().Count() })
            .OrderByDescending(article => article.Reads).ThenBy(article => article.Title).Take(5)
            .Select(article => new AdminArticleReads(article.Title, article.Reads, article.Unique)).ToListAsync(ct);
        var clicks = await db.EquipmentClicks.Where(click => click.ClickedAt >= from && click.ClickedAt <= now && click.Equipment != null)
            .GroupBy(click => new { click.EquipmentId, click.Equipment!.Name })
            .Select(group => new { group.Key.Name, Clicks = group.Count() })
            .OrderByDescending(item => item.Clicks).ThenBy(item => item.Name).Take(5)
            .Select(item => new AdminAffiliateClicks(item.Name, item.Clicks)).ToListAsync(ct);

        var signups = await db.Users.OrderByDescending(user => user.CreatedAt)
            .Select(user => user.CreatedAt).Take(10).ToListAsync(ct);
        var reports = await db.Reports.OrderByDescending(report => report.CreatedAt)
            .Select(report => report.CreatedAt).Take(10).ToListAsync(ct);
        var purchases = await paid.OrderByDescending(order => order.CreatedAt)
            .Select(order => order.CreatedAt).Take(10).ToListAsync(ct);
        var published = await db.Articles.Where(article => article.PublishedAt <= DateTime.UtcNow)
            .OrderByDescending(article => article.PublishedAt)
            .Select(article => article.PublishedAt!.Value).Take(10).ToListAsync(ct);
        var activity = signups.Select(at => new AdminActivity(at, "Signup"))
            .Concat(reports.Select(at => new AdminActivity(at, "Report")))
            .Concat(purchases.Select(at => new AdminActivity(at, "Purchase")))
            .Concat(published.Select(at => new AdminActivity(at, "Article")))
            .OrderByDescending(item => item.At).Take(10).ToList();

        var credits = db.CreditTransactions;
        return View(new AdminStatsViewModel(
            await db.Users.CountAsync(ct),
            await db.SleepEntries.CountAsync(night => night.Date >= monthStart && night.Date <= today, ct),
            await db.Reports.CountAsync(ct),
            await db.Reports.CountAsync(report => report.CreatedAt >= monthStart, ct),
            await credits.Where(item => item.Type == CreditTransactionType.Spend).SumAsync(item => -(long)item.Amount, ct),
            await credits.SumAsync(item => (long)item.Amount, ct),
            await monthlyPaid.CountAsync(ct), revenue, activity, days, registrationSeries, reportSeries, articles, clicks));
    }
}
