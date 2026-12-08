using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator), AutoValidateAntiforgeryToken]
public class ArticlesController(AppDbContext db, IStringLocalizer<SharedResource> localizer,
    ArticlePhotos photos, ILogger<ArticlesController> logger) : Controller
{
    [HttpGet("admin/articles")]
    public async Task<IActionResult> Index(ArticleType? type, string? q, CancellationToken ct)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        if ((q?.Length ?? 0) > 100)
            return BadRequest();

        var articles = db.Articles.AsNoTracking();
        if (type.HasValue)
            articles = articles.Where(article => article.Type == type.Value);
        if (q is not null)
            articles = articles.Where(article => article.Title.Contains(q) || article.Summary.Contains(q) ||
                (article.Tags != null && article.Tags.Contains(q)));

        ViewData["FilterQ"] = q;
        ViewData["FilterType"] = type?.ToString();
        return View(await articles.OrderBy(article => article.Title).ThenBy(article => article.Id)
            .Select(article => new AdminArticleListItem(article.Id, article.Title, article.Type, article.PublishedAt,
                db.ArticleViews.Count(view => view.ArticleId == article.Id),
                db.ArticleViews.Where(view => view.ArticleId == article.Id)
                    .Select(view => view.VisitorHash).Distinct().Count())).ToListAsync(ct));
    }

    [HttpGet("admin/articles/new")]
    public IActionResult Create() => View("Form", new ArticleEditViewModel
    {
        AuthorEmail = User.Identity?.Name
    });

    [HttpPost("admin/articles/new")]
    public Task<IActionResult> Create(ArticleEditViewModel form, CancellationToken ct) =>
        SaveAsync(new Article { AuthorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) }, form, ct);

    [HttpGet("admin/articles/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var article = await db.Articles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (article is null)
            return NotFound();

        var form = BuildForm(article);
        await PopulateReadStatisticsAsync(article.Id, form, ct);
        return View("Form", form);
    }

    [HttpPost("admin/articles/{id:int}/edit")]
    public async Task<IActionResult> Edit([FromRoute] int id, ArticleEditViewModel form, CancellationToken ct)
    {
        var article = await db.Articles.FindAsync([id], ct);
        return article is null ? NotFound() : await SaveAsync(article, form, ct);
    }

    [HttpPost("admin/articles/{id:int}/delete")]
    public async Task<IActionResult> Delete([FromRoute] int id, [FromForm] bool confirmDelete, CancellationToken ct)
    {
        var article = await db.Articles.FindAsync([id], ct);
        if (article is null)
            return NotFound();

        if (!confirmDelete)
        {
            ModelState.AddModelError(nameof(ArticleEditViewModel.ConfirmDelete), localizer["Admin.Content.ConfirmRequired"]);
            return View("Form", BuildForm(article));
        }

        db.Articles.Remove(article);
        try
        {
            await db.SaveChangesAsync(ct);
            photos.TryDelete(article.CoverImageUrl);
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
    }

    private async Task<IActionResult> SaveAsync(Article article, ArticleEditViewModel form, CancellationToken ct)
    {
        form.Id = article.Id == 0 ? null : article.Id;
        form.CurrentCoverImageUrl = article.CoverImageUrl;
        await PopulateDisplayDetailsAsync(article, form, ct);
        if (form.CoverImageFile is not null)
            ModelState.Remove(nameof(form.CoverImageUrl));
        var coverImageUrl = string.IsNullOrWhiteSpace(form.CoverImageUrl)
            ? article.CoverImageUrl
            : form.CoverImageUrl.Trim();
        if (form.CoverImageFile is null && string.IsNullOrWhiteSpace(coverImageUrl))
            ModelState.AddModelError(nameof(form.CoverImageUrl), localizer["Admin.Articles.ImageRequired"]);
        if (form.CoverImageFile is null && !string.IsNullOrWhiteSpace(coverImageUrl) &&
            coverImageUrl != article.CoverImageUrl &&
            (!Uri.TryCreate(coverImageUrl, UriKind.Absolute, out var image) ||
             string.IsNullOrEmpty(image.Host) || image.Scheme is not ("http" or "https")))
            ModelState.AddModelError(nameof(form.CoverImageUrl), localizer["Admin.Content.InvalidUrl"]);
        if (!ModelState.IsValid)
            return View("Form", form);

        if (await db.Articles.AnyAsync(item => item.Slug == form.Slug && item.Id != article.Id, ct))
            return DuplicateSlug(form);

        string? uploaded = null;
        if (form.CoverImageFile is { } file)
        {
            try
            {
                uploaded = await photos.SaveAsync(file, ct);
            }
            catch (IOException)
            {
                ModelState.AddModelError(nameof(form.CoverImageFile), localizer["Admin.Articles.ImageSaveFailed"]);
                return View("Form", form);
            }
            catch (UnauthorizedAccessException)
            {
                ModelState.AddModelError(nameof(form.CoverImageFile), localizer["Admin.Articles.ImageSaveFailed"]);
                return View("Form", form);
            }

            if (uploaded is null)
            {
                ModelState.AddModelError(nameof(form.CoverImageFile), localizer["Admin.Articles.ImageInvalid"]);
                return View("Form", form);
            }
        }

        article.Title = form.Title.Trim();
        article.Slug = form.Slug;
        article.Type = form.Type;
        article.Summary = form.Summary.Trim();
        article.Body = form.Body.Trim();
        var previousCover = article.CoverImageUrl;
        article.CoverImageUrl = uploaded ?? coverImageUrl;
        article.Tags = form.Tags is null ? null : string.Join(",", form.Tags.Split(',', StringSplitOptions.TrimEntries |
            StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase));
        article.PublishedAt = form.IsPublished ? article.PublishedAt ?? DateTime.UtcNow : null;
        if (article.Id == 0)
            db.Articles.Add(article);

        try
        {
            await db.SaveChangesAsync(ct);
            if (previousCover != article.CoverImageUrl) photos.TryDelete(previousCover);
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            photos.TryDelete(uploaded);
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 }
            or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            photos.TryDelete(uploaded);
            return DuplicateSlug(form);
        }
        catch (DbUpdateException error)
        {
            photos.TryDelete(uploaded);
            logger.LogError(error, "Impossible d’enregistrer un article.");
            ModelState.AddModelError(string.Empty, localizer["Admin.Articles.SaveFailed"]);
            return View("Form", form);
        }
    }

    private IActionResult DuplicateSlug(ArticleEditViewModel form)
    {
        ModelState.AddModelError(nameof(form.Slug), localizer["Admin.Articles.DuplicateSlug"]);
        return View("Form", form);
    }

    private async Task PopulateDisplayDetailsAsync(Article article, ArticleEditViewModel form, CancellationToken ct)
    {
        form.PublishedAt = article.PublishedAt;
        form.AuthorEmail = article.AuthorUserId is null
            ? User.Identity?.Name
            : await db.Users.Where(user => user.Id == article.AuthorUserId)
                .Select(user => user.Email).SingleOrDefaultAsync(ct);
        if (article.Id != 0)
            await PopulateReadStatisticsAsync(article.Id, form, ct);
    }

    private async Task PopulateReadStatisticsAsync(int articleId, ArticleEditViewModel form, CancellationToken ct)
    {
        var from = DateTime.UtcNow.AddDays(-30);
        var views = db.ArticleViews.Where(view => view.ArticleId == articleId && view.ViewedAt >= from);
        form.ViewsLast30Days = await views.CountAsync(ct);
        form.UniqueReadersLast30Days = await views.Select(view => view.VisitorHash).Distinct().CountAsync(ct);
    }

    private static ArticleEditViewModel BuildForm(Article article) => new()
    {
        Id = article.Id,
        Title = article.Title,
        Slug = article.Slug,
        Type = article.Type,
        Summary = article.Summary,
        Body = article.Body,
        CoverImageUrl = article.CoverImageUrl,
        CurrentCoverImageUrl = article.CoverImageUrl,
        Tags = article.Tags,
        IsPublished = article.PublishedAt.HasValue
    };
}
