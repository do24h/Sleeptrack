using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator), AutoValidateAntiforgeryToken]
public class EquipmentController(AppDbContext db, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("admin/equipment")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await db.Equipment.AsNoTracking().OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id).ToListAsync(ct));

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
        if (!Uri.TryCreate(form.AffiliateUrl, UriKind.Absolute, out var partner) || string.IsNullOrEmpty(partner.Host))
            ModelState.AddModelError(nameof(form.AffiliateUrl), localizer["Admin.Content.InvalidUrl"]);
        if (form.ImageUrl is not null &&
            (!Uri.TryCreate(form.ImageUrl, UriKind.Absolute, out var image) || string.IsNullOrEmpty(image.Host)))
            ModelState.AddModelError(nameof(form.ImageUrl), localizer["Admin.Content.InvalidUrl"]);
        if (!ModelState.IsValid)
            return View("Form", form);

        item.Name = form.Name.Trim();
        item.Description = form.Description.Trim();
        item.Category = form.Category.Trim();
        item.DisplayOrder = form.DisplayOrder;
        item.ImageUrl = form.ImageUrl;
        item.AffiliateUrl = form.AffiliateUrl;
        if (item.Id == 0)
            db.Equipment.Add(item);

        return await SaveChangesAsync(ct);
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
        ImageUrl = item.ImageUrl,
        AffiliateUrl = item.AffiliateUrl
    };
}
