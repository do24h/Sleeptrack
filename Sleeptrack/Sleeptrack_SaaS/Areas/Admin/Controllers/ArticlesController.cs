using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator), AutoValidateAntiforgeryToken]
public class ArticlesController(AppDbContext db, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("admin/articles")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await db.Articles.AsNoTracking().OrderBy(article => article.Title).ThenBy(article => article.Id)
            .Select(article => new AdminArticleListItem(article.Id, article.Title, article.Type, article.PublishedAt,
                db.ArticleViews.Count(view => view.ArticleId == article.Id),
                db.ArticleViews.Where(view => view.ArticleId == article.Id)
                    .Select(view => view.VisitorHash).Distinct().Count())).ToListAsync(ct));

    [HttpGet("admin/articles/new")]
    public IActionResult Create() => View("Form", new ArticleEditViewModel());

    [HttpPost("admin/articles/new")]
    public Task<IActionResult> Create(ArticleEditViewModel form, CancellationToken ct) =>
        SaveAsync(new Article { AuthorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) }, form, ct);

    [HttpGet("admin/articles/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var article = await db.Articles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        return article is null ? NotFound() : View("Form", BuildForm(article));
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
        if (!ModelState.IsValid)
            return View("Form", form);

        if (await db.Articles.AnyAsync(item => item.Slug == form.Slug && item.Id != article.Id, ct))
            return DuplicateSlug(form);

        article.Title = form.Title.Trim();
        article.Slug = form.Slug;
        article.Type = form.Type;
        article.Summary = form.Summary.Trim();
        article.Body = form.Body.Trim();
        article.CoverImageUrl = form.CoverImageUrl?.Trim();
        article.Tags = form.Tags is null ? null : string.Join(",", form.Tags.Split(',', StringSplitOptions.TrimEntries |
            StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.OrdinalIgnoreCase));
        article.PublishedAt = form.IsPublished ? article.PublishedAt ?? DateTime.UtcNow : null;
        if (article.Id == 0)
            db.Articles.Add(article);

        try
        {
            await db.SaveChangesAsync(ct);
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            return NotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return DuplicateSlug(form);
        }
    }

    private IActionResult DuplicateSlug(ArticleEditViewModel form)
    {
        ModelState.AddModelError(nameof(form.Slug), localizer["Admin.Articles.DuplicateSlug"]);
        return View("Form", form);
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
        Tags = article.Tags,
        IsPublished = article.PublishedAt.HasValue
    };
}
