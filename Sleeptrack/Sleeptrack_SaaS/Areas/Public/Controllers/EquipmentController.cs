using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Public.Controllers;

[Area("Public")]
public class EquipmentController(AppDbContext db, EquipmentPhotos photos) : Controller
{
    [HttpGet("equipment/{id:int}/partner")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Partner(int id, CancellationToken ct)
    {
        var item = await db.Equipment.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (item?.GetAffiliateUri() is not { } partner)
            return NotFound();

        db.EquipmentClicks.Add(new EquipmentClick { EquipmentId = id });
        await db.SaveChangesAsync(ct);
        return Redirect(partner.AbsoluteUri);
    }

    [HttpGet("equipment/photos/{fileName}")]
    public IActionResult Photo(string fileName)
    {
        if (photos.Find(fileName) is not { } photo)
            return NotFound();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(photo.Path, photo.ContentType);
    }

    [HttpGet("equipment")]
    public async Task<IActionResult> Index(string? q, string? category, CancellationToken ct)
    {
        if ((q?.Length ?? 0) > 200 || (category?.Length ?? 0) > 60)
            return BadRequest();

        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim();
        var equipment = db.Equipment.AsNoTracking();
        var categories = await equipment.Select(item => item.Category).Distinct().OrderBy(value => value).ToListAsync(ct);
        if (q is not null)
            equipment = equipment.Where(item => item.Name.Contains(q) || item.Category.Contains(q) || item.Description.Contains(q));
        if (category is not null)
            equipment = equipment.Where(item => item.Category == category);

        return View(new EquipmentCatalogViewModel
        {
            Search = q,
            Category = category,
            Categories = categories,
            Items = await equipment.OrderBy(item => item.DisplayOrder).ThenBy(item => item.Id).ToListAsync(ct)
        });
    }
}
