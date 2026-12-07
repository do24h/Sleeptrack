using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class ArticlesController(AppDbContext db, ArticlePhotos photos) : Controller
{
    private const string ReaderCookie = "Sleeptrack.ArticleReader";

    private IQueryable<Article> PublishedArticles =>
        db.Articles.AsNoTracking().Where(article => article.PublishedAt <= DateTime.UtcNow);

    [HttpGet("articles")]
    public async Task<IActionResult> Index(string? q, ArticleType? type, string? tag, CancellationToken ct)
    {
        if (!ModelState.IsValid || (q?.Length ?? 0) > 200 || (tag?.Length ?? 0) > 200)
            return BadRequest();

        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        tag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();

        var articles = PublishedArticles;
        var rawTags = await articles.Where(article => article.Tags != null)
            .Select(article => article.Tags!).Distinct().ToListAsync(ct);

        if (type.HasValue)
            articles = articles.Where(article => article.Type == type.Value);

        if (q is not null)
            articles = articles.Where(article => article.Title.Contains(q) || article.Summary.Contains(q) ||
                (article.Tags != null && article.Tags.Contains(q)));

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
            Search = q,
            Type = type,
            Tag = tag,
            Tags = rawTags.SelectMany(value => value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToArray(),
            Articles = await articles.OrderByDescending(article => article.PublishedAt).ThenBy(article => article.Id)
                .Select(article => new Article
                {
                    Id = article.Id,
                    Title = article.Title,
                    Slug = article.Slug,
                    Type = article.Type,
                    Summary = article.Summary,
                    Tags = article.Tags,
                    CoverImageUrl = article.CoverImageUrl
                }).ToListAsync(ct)
        });
    }

    [HttpGet("articles/photos/{fileName}")]
    public IActionResult Photo(string fileName)
    {
        var photo = photos.Find(fileName);
        return photo is null ? NotFound() : PhysicalFile(photo.Value.Path, photo.Value.ContentType);
    }

    [HttpGet("articles/{slug}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        var article = await PublishedArticles.SingleOrDefaultAsync(item => item.Slug == slug, ct);
        if (article is null)
            return NotFound();

        if (!Guid.TryParseExact(Request.Cookies[ReaderCookie], "N", out var reader))
        {
            reader = Guid.NewGuid();
            Response.Cookies.Append(ReaderCookie, reader.ToString("N"), new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = Request.PathBase.Add("/articles").Value,
                MaxAge = TimeSpan.FromDays(30)
            });
        }

        var articleReader = Encoding.UTF8.GetBytes($"{article.Id}:{reader:N}");
        db.ArticleViews.Add(new ArticleView
        {
            ArticleId = article.Id,
            VisitorHash = Convert.ToHexString(SHA256.HashData(articleReader))
        });
        await db.SaveChangesAsync(ct);
        return View(article);
    }
}
