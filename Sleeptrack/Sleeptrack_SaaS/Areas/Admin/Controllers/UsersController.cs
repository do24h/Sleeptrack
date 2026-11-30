using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Sleeptrack_SaaS.Data;
using Sleeptrack_SaaS.Models.Entities;
using Sleeptrack_SaaS.Models.ViewModels;
using Sleeptrack_SaaS.Services;

namespace Sleeptrack_SaaS.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = AppRoles.Administrator), AutoValidateAntiforgeryToken]
public class UsersController(AppDbContext db, UserManager<ApplicationUser> users,
    ICreditService credits, IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet("admin/users")]
    public async Task<IActionResult> Index(string? search, CancellationToken ct)
    {
        var accounts = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            accounts = accounts.Where(user => user.Email != null && user.Email.Contains(search.Trim()));

        var now = DateTimeOffset.UtcNow;
        var rows = await accounts.OrderBy(user => user.Email).ThenBy(user => user.Id)
            .Select(user => new UserListItemViewModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? user.Id,
                CreatedAt = user.CreatedAt,
                IsLocked = user.LockoutEnabled && user.LockoutEnd > now,
                Role = (from membership in db.UserRoles
                        join role in db.Roles on membership.RoleId equals role.Id
                        where membership.UserId == user.Id && role.Name == AppRoles.Administrator
                        select role.Name).Any() ? AppRoles.Administrator : AppRoles.User,
                CreditBalance = db.CreditTransactions.Where(transaction => transaction.UserId == user.Id)
                    .OrderByDescending(transaction => transaction.CreatedAt).ThenByDescending(transaction => transaction.Id)
                    .Select(transaction => transaction.Balance).FirstOrDefault()
            }).ToListAsync(ct);

        return View(new UserListViewModel { Search = search, Users = rows });
    }

    [HttpGet("admin/users/{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id);
        return user is null ? NotFound() : View(await BuildEditModelAsync(user, ct));
    }

    [HttpPost("admin/users/{id}/edit")]
    public async Task<IActionResult> Edit([FromRoute] string id, [FromForm] string? role, CancellationToken ct)
    {
        return await ModifyAsync(id, async user =>
        {
            if (role is not (AppRoles.User or AppRoles.Administrator))
            {
                ModelState.AddModelError(nameof(UserEditViewModel.Role), localizer["Admin.Users.InvalidRole"]);
                return false;
            }

            var opposite = role == AppRoles.User ? AppRoles.Administrator : AppRoles.User;
            if (!await users.IsInRoleAsync(user, role) && !Check(await users.AddToRoleAsync(user, role)))
                return false;
            if (await users.IsInRoleAsync(user, opposite) && !Check(await users.RemoveFromRoleAsync(user, opposite)))
                return false;

            return Check(await users.UpdateSecurityStampAsync(user));
        }, ct);
    }

    [HttpPost("admin/users/{id}/lockout")]
    public Task<IActionResult> Lockout([FromRoute] string id, [FromForm] bool locked, CancellationToken ct) =>
        ModifyAsync(id, async user =>
        {
            if (locked && !user.LockoutEnabled && !Check(await users.SetLockoutEnabledAsync(user, true)))
                return false;
            if (user.LockoutEnabled && !Check(await users.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.MaxValue : null)))
                return false;
            if (!locked && !Check(await users.ResetAccessFailedCountAsync(user)))
                return false;

            return Check(await users.UpdateSecurityStampAsync(user));
        }, ct);

    [HttpPost("admin/users/{id}/delete")]
    public Task<IActionResult> Delete([FromRoute] string id, [FromForm] bool confirmDelete, CancellationToken ct) =>
        ModifyAsync(id, async user =>
        {
            if (confirmDelete)
                return Check(await users.DeleteAsync(user));

            ModelState.AddModelError(nameof(UserEditViewModel.ConfirmDelete), localizer["Admin.Users.ConfirmRequired"]);
            return false;
        }, ct, redirectToList: true);

    private async Task<IActionResult> ModifyAsync(string id, Func<ApplicationUser, Task<bool>> apply,
        CancellationToken ct, bool redirectToList = false)
    {
        var actorId = users.GetUserId(User);
        if (id == actorId)
            return Forbid();

        await using (var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct))
        {
            var actor = actorId is null ? null : await users.FindByIdAsync(actorId);
            if (actor is null || await users.IsLockedOutAsync(actor) || !await users.IsInRoleAsync(actor, AppRoles.Administrator))
                return Forbid();

            var user = await users.FindByIdAsync(id);
            if (user is null)
                return NotFound();
            if (user.Id == actor.Id)
                return Forbid();

            if (ModelState.IsValid && await apply(user))
            {
                await transaction.CommitAsync(ct);
                return redirectToList ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Edit), new { id });
            }

            await transaction.RollbackAsync(ct);
        }

        db.ChangeTracker.Clear();
        var persistedUser = await users.FindByIdAsync(id);
        return persistedUser is null ? NotFound() : View("Edit", await BuildEditModelAsync(persistedUser, ct));
    }

    private async Task<UserEditViewModel> BuildEditModelAsync(ApplicationUser user, CancellationToken ct) =>
        new()
        {
            Id = user.Id,
            Email = user.Email ?? user.UserName ?? user.Id,
            Role = await users.IsInRoleAsync(user, AppRoles.Administrator) ? AppRoles.Administrator : AppRoles.User,
            IsLocked = await users.IsLockedOutAsync(user),
            CreditBalance = await credits.GetBalanceAsync(user.Id, ct),
            CanManage = user.Id != users.GetUserId(User)
        };

    private bool Check(IdentityResult result)
    {
        if (!result.Succeeded)
            ModelState.AddModelError(string.Empty, localizer["Admin.Users.SaveError"]);

        return result.Succeeded;
    }
}
