using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Dtos;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Controllers.Api;

/// <summary>Read-only public catalog endpoints for published articles and equipment.</summary>
[ApiController]
[AllowAnonymous]
[Route("api")]
[Produces("application/json")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CatalogController(AppDbContext db) : ControllerBase
{
    [HttpGet("articles")]
    [ProducesResponseType<List<ArticleDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ArticleDto>>> ListArticles(
        CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0,
        [Range(1, 100)] int limit = 20,
        string? q = null,
        ArticleType? type = null,
        string? tag = null)
    {
        if ((q?.Length ?? 0) > 200 || (tag?.Length ?? 0) > 100 || tag?.Contains(',') == true)
            return BadRequest();

        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        tag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();

        var articles = db.Articles.AsNoTracking()
            .Where(article => article.PublishedAt <= DateTime.UtcNow);

        if (type.HasValue)
            articles = articles.Where(article => article.Type == type.Value);

        if (q is not null)
            articles = articles.Where(article => article.Title.Contains(q) || article.Summary.Contains(q) ||
                (article.Tags != null && article.Tags.Contains(q)));

        if (tag is not null)
        {
            var token = "," + tag.ToLowerInvariant() + ",";
            articles = articles.Where(article => article.Tags != null &&
                ("," + article.Tags.Trim().ToLower().Replace(", ", ",").Replace(" ,", ",") + ",").Contains(token));
        }

        var rows = await articles.OrderByDescending(article => article.PublishedAt).ThenBy(article => article.Id)
            .Skip(offset).Take(limit)
            .Select(article => new
            {
                article.Id,
                article.Title,
                article.Slug,
                article.Type,
                article.Summary,
                article.CoverImageUrl,
                article.Tags,
                article.PublishedAt
            }).ToListAsync(ct);

        return rows.Select(article => new ArticleDto(
            article.Id,
            article.Title,
            article.Slug,
            article.Type.ToString(),
            article.Summary,
            article.CoverImageUrl,
            ParseTags(article.Tags),
            article.PublishedAt)).ToList();
    }

    [HttpGet("articles/{slug}")]
    [ProducesResponseType<ArticleDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleDetailsDto>> GetArticle(string slug, CancellationToken ct)
    {
        var article = await db.Articles.AsNoTracking()
            .Where(item => item.Slug == slug && item.PublishedAt <= DateTime.UtcNow)
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.Slug,
                item.Type,
                item.Summary,
                item.Body,
                item.CoverImageUrl,
                item.Tags,
                item.PublishedAt
            }).SingleOrDefaultAsync(ct);

        if (article is null)
            return NotFound();

        return new ArticleDetailsDto(
            article.Id,
            article.Title,
            article.Slug,
            article.Type.ToString(),
            article.Summary,
            article.Body,
            article.CoverImageUrl,
            ParseTags(article.Tags),
            article.PublishedAt);
    }

    [HttpGet("equipment")]
    [ProducesResponseType<List<EquipmentDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<EquipmentDto>>> ListEquipment(
        CancellationToken ct,
        [Range(0, int.MaxValue)] int offset = 0,
        [Range(1, 100)] int limit = 20,
        string? q = null,
        string? category = null)
    {
        if ((q?.Length ?? 0) > 200 || (category?.Length ?? 0) > 60)
            return BadRequest();

        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();

        var equipment = db.Equipment.AsNoTracking();
        if (category is not null)
            equipment = equipment.Where(item => item.Category == category);
        if (q is not null)
            equipment = equipment.Where(item => item.Name.Contains(q) || item.Description.Contains(q) ||
                item.Category.Contains(q));

        var rows = await equipment.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id)
            .Skip(offset).Take(limit)
            .Select(item => new
            {
                item.Id,
                item.Name,
                item.Description,
                item.ImageUrl,
                item.Category,
                item.AffiliateUrl
            }).ToListAsync(ct);

        return rows.Select(item => new EquipmentDto(
            item.Id,
            item.Name,
            item.Description,
            item.ImageUrl,
            item.Category,
            item.AffiliateUrl)).ToList();
    }

    [HttpGet("equipment/{id:int}")]
    [ProducesResponseType<EquipmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentDto>> GetEquipment(int id, CancellationToken ct)
    {
        var item = await db.Equipment.AsNoTracking().Where(equipment => equipment.Id == id)
            .Select(equipment => new EquipmentDto(
                equipment.Id,
                equipment.Name,
                equipment.Description,
                equipment.ImageUrl,
                equipment.Category,
                equipment.AffiliateUrl))
            .SingleOrDefaultAsync(ct);

        return item is null ? NotFound() : item;
    }

    private static IReadOnlyList<string> ParseTags(string? tags) =>
        (tags ?? string.Empty).Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
