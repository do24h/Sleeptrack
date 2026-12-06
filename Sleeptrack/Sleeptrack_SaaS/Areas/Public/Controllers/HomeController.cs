using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class HomeController(AppDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var articles = await db.Articles.AsNoTracking()
            .Where(article => article.PublishedAt <= now)
            .OrderByDescending(article => article.PublishedAt).ThenByDescending(article => article.Id)
            .Take(3)
            .Select(article => new Article
            {
                Title = article.Title,
                Slug = article.Slug,
                Summary = article.Summary,
                CoverImageUrl = article.CoverImageUrl
            })
            .ToListAsync(ct);
        return View(articles);
    }

    [HttpGet("error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("~/Views/Shared/Error.cshtml", new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
}
