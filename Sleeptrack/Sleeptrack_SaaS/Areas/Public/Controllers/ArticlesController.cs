using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class ArticlesController(AppDbContext db) : Controller
{
    private IQueryable<Article> PublishedArticles =>
        db.Articles.AsNoTracking().Where(article => article.PublishedAt <= DateTime.UtcNow);

    [HttpGet("articles")]
    public async Task<IActionResult> Index(ArticleType? type, string? tag, CancellationToken ct)
    {
        if (!ModelState.IsValid || (tag?.Length ?? 0) > 200)
            return BadRequest();

        tag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();

        var articles = PublishedArticles;
        var rawTags = await articles.Where(article => article.Tags != null)
            .Select(article => article.Tags!).Distinct().ToListAsync(ct);

        if (type.HasValue)
            articles = articles.Where(article => article.Type == type.Value);

        if (tag is not null)
        {
            if (tag.Contains(','))
                return BadRequest();

            var token = "," + tag.ToLowerInvariant() + ",";
            articles = articles.Where(article => article.Tags != null &&
                ("," + article.Tags.Trim().ToLower().Replace(", ", ",").Replace(" ,", ",") + ",").Contains(token));
        }

        return View(new ArticleCatalogViewModel
        {
            Type = type,
            Tag = tag,
            Tags = rawTags.SelectMany(value => value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToArray(),
            Articles = await articles.OrderByDescending(article => article.PublishedAt).ThenBy(article => article.Id)
                .Select(article => new Article
                {
                    Title = article.Title,
                    Slug = article.Slug,
                    Type = article.Type,
                    Summary = article.Summary,
                    Tags = article.Tags,
                    CoverImageUrl = article.CoverImageUrl
                }).ToListAsync(ct)
        });
    }

    [HttpGet("articles/{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var article = await PublishedArticles.SingleOrDefaultAsync(item => item.Slug == slug, ct);
        return article is null ? NotFound() : View(article);
    }
}
