using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator), AutoValidateAntiforgeryToken]
public class EquipmentController(AppDbContext db, IStringLocalizer<SharedResource> localizer, EquipmentPhotos photos, ILogger<EquipmentController> logger) : Controller
{
    [HttpGet("admin/equipment")]
    public async Task<IActionResult> Index(string? q, string? category, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var start = now.AddDays(-30);
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        if ((q?.Length ?? 0) > 100 || (category?.Length ?? 0) > 60)
            return BadRequest();

        var equipment = db.Equipment.AsNoTracking();
        var categories = await equipment.Select(item => item.Category).Distinct().OrderBy(value => value).ToListAsync(ct);
        if (category is not null)
            equipment = equipment.Where(item => item.Category == category);
        if (q is not null)
            equipment = equipment.Where(item => item.Name.Contains(q) || item.Description.Contains(q) || item.Category.Contains(q));

        ViewData["FilterQ"] = q;
        ViewData["FilterCategory"] = category;
        ViewData["Categories"] = categories;
        var items = await equipment.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id)
            .Select(item => new AdminEquipmentListItem(item.Id, item.Name, item.Category, item.DisplayOrder,
                db.EquipmentClicks.Count(click => click.EquipmentId == item.Id &&
                    click.ClickedAt >= start && click.ClickedAt <= now)))
            .ToListAsync(ct);
        return View(items);
    }

    [HttpGet("admin/equipment/new")]
    public IActionResult Create() => View("Form", new EquipmentEditViewModel());

    [HttpPost("admin/equipment/new")]
    public Task<IActionResult> Create(EquipmentEditViewModel form, CancellationToken ct) =>
        SaveAsync(new Equipment(), form, ct);

    [HttpGet("admin/equipment/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var item = await db.Equipment.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        return item is null ? NotFound() : View("Form", BuildForm(item));
    }

    [HttpPost("admin/equipment/{id:int}/edit")]
    public async Task<IActionResult> Edit([FromRoute] int id, EquipmentEditViewModel form, CancellationToken ct)
    {
        var item = await db.Equipment.FindAsync([id], ct);
        return item is null ? NotFound() : await SaveAsync(item, form, ct);
    }

    [HttpPost("admin/equipment/{id:int}/delete")]
    public async Task<IActionResult> Delete([FromRoute] int id, [FromForm] bool confirmDelete, CancellationToken ct)
    {
        var item = await db.Equipment.FindAsync([id], ct);
        if (item is null)
            return NotFound();

        if (!confirmDelete)
        {
            ModelState.AddModelError(nameof(EquipmentEditViewModel.ConfirmDelete), localizer["Admin.Content.ConfirmRequired"]);
            return View("Form", BuildForm(item));
        }

        db.Equipment.Remove(item);
        return await SaveChangesAsync(ct);
    }

    private async Task<IActionResult> SaveAsync(Equipment item, EquipmentEditViewModel form, CancellationToken ct)
    {
        form.Id = item.Id == 0 ? null : item.Id;
        form.CurrentImageUrl = item.ImageUrl;
        if (form.ImageFile is not null)
            ModelState.Remove(nameof(form.ImageUrl));
        if (!string.IsNullOrWhiteSpace(form.AffiliateUrl) &&
            (!Uri.TryCreate(form.AffiliateUrl, UriKind.Absolute, out var partner) || string.IsNullOrEmpty(partner.Host)))
            ModelState.AddModelError(nameof(form.AffiliateUrl), localizer["Admin.Content.InvalidUrl"]);
        var imageUrl = form.ImageUrl?.Trim();
        if (form.ImageFile is null && string.IsNullOrWhiteSpace(imageUrl) && string.IsNullOrWhiteSpace(item.ImageUrl))
            ModelState.AddModelError(nameof(form.ImageUrl), localizer["Admin.Equipment.ImageRequired"]);
        if (form.ImageFile is null && !string.IsNullOrWhiteSpace(imageUrl) && imageUrl != item.ImageUrl &&
            (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var image) ||
             string.IsNullOrEmpty(image.Host) || image.Scheme is not ("http" or "https")))
            ModelState.AddModelError(nameof(form.ImageUrl), localizer["Admin.Content.InvalidUrl"]);
        if (!ModelState.IsValid)
            return View("Form", form);

        string? uploaded = null;
        if (form.ImageFile is { } file)
        {
            try
            {
                uploaded = await photos.SaveAsync(file, ct);
            }
            catch (IOException)
            {
                ModelState.AddModelError(nameof(form.ImageFile), localizer["Admin.Equipment.ImageSaveFailed"]);
                return View("Form", form);
            }
            catch (UnauthorizedAccessException)
            {
                ModelState.AddModelError(nameof(form.ImageFile), localizer["Admin.Equipment.ImageSaveFailed"]);
                return View("Form", form);
            }

            if (uploaded is null)
            {
                ModelState.AddModelError(nameof(form.ImageFile), localizer["Admin.Equipment.ImageInvalid"]);
                return View("Form", form);
            }
        }

        item.Name = form.Name.Trim();
        item.Description = form.Description.Trim();
        item.Category = form.Category.Trim();
        item.DisplayOrder = form.DisplayOrder;
        var previousImage = item.ImageUrl;
        item.ImageUrl = uploaded ?? (string.IsNullOrWhiteSpace(imageUrl) ? previousImage : imageUrl);
        item.AffiliateUrl = form.AffiliateUrl;
        if (item.Id == 0)
            db.Equipment.Add(item);

        try
        {
            await db.SaveChangesAsync(ct);
            if (previousImage != item.ImageUrl) photos.TryDelete(previousImage);
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            photos.TryDelete(uploaded);
            return NotFound();
        }
        catch (DbUpdateException error)
        {
            photos.TryDelete(uploaded);
            logger.LogError(error, "Impossible d’enregistrer un équipement.");
            ModelState.AddModelError(string.Empty, localizer["Admin.Equipment.SaveFailed"]);
            return View("Form", form);
        }
    }

    private async Task<IActionResult> SaveChangesAsync(CancellationToken ct)
    {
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

    private static EquipmentEditViewModel BuildForm(Equipment item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Description = item.Description,
        Category = item.Category,
        DisplayOrder = item.DisplayOrder,
        CurrentImageUrl = item.ImageUrl,
        AffiliateUrl = item.AffiliateUrl
    };
}
