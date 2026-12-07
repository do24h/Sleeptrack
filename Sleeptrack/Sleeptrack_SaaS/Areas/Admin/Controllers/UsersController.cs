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
    ICreditService credits, IAccountEmailSender emailSender, IStringLocalizer<SharedResource> localizer,
    ILogger<UsersController> logger) : Controller
{
    private const int DeletionGracePeriodDays = 30;

    [HttpGet("admin/users")]
    public async Task<IActionResult> Index(string? search, string? filter, CancellationToken ct)
    {
        var accounts = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            accounts = accounts.Where(user => user.Email != null && user.Email.Contains(search.Trim()));

        var now = DateTimeOffset.UtcNow;
        var selectedFilter = filter?.Trim().ToLowerInvariant();
        if (selectedFilter is not ("user" or "administrator" or "blocked"))
            selectedFilter = "all";

        var administratorIds = db.UserRoles
            .Join(db.Roles, membership => membership.RoleId, role => role.Id,
                (membership, role) => new { membership.UserId, role.Name })
            .Where(membership => membership.Name == AppRoles.Administrator)
            .Select(membership => membership.UserId);

        if (selectedFilter == "administrator")
            accounts = accounts.Where(user => administratorIds.Contains(user.Id));
        else if (selectedFilter == "user")
            accounts = accounts.Where(user => !administratorIds.Contains(user.Id));
        else if (selectedFilter == "blocked")
            accounts = accounts.Where(user => user.LockoutEnabled && user.LockoutEnd > now);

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

        return View(new UserListViewModel { Search = search, Filter = selectedFilter, Users = rows });
    }

    [HttpGet("admin/users/create")]
    public IActionResult Create() => View(new AdminUserCreateViewModel());

    [HttpPost("admin/users/create")]
    public async Task<IActionResult> Create(AdminUserCreateViewModel model, CancellationToken ct)
    {
        // Member accounts must use the normal registration flow so the member can
        // provide their own profile data and consent.
        if (model.Role == AppRoles.User)
            return RedirectToAction("Register", "Account", new { area = "Public" });

        if (model.Role != AppRoles.Administrator)
            ModelState.AddModelError(nameof(model.Role), localizer["Admin.Users.InvalidRole"]);

        if (!ModelState.IsValid)
            return View(model);

        if (await users.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), localizer["Admin.Users.EmailExists"]);
            return View(model);
        }

        var account = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            DateOfBirth = new DateTime(2000, 1, 1),
            Timezone = TimeZones.Default,
            TargetSleepHours = 8,
            Goal = null
        };

        await using (var transaction = await db.Database.BeginTransactionAsync(ct))
        {
            var createResult = await users.CreateAsync(account, model.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            var roleResult = await users.AddToRoleAsync(account, AppRoles.Administrator);
            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(model);
            }

            await transaction.CommitAsync(ct);
        }

        try
        {
            var code = await users.GenerateEmailConfirmationTokenAsync(account);
            var confirmationLink = Url.Action("ConfirmEmail", "Account", new
            {
                area = "Public", userId = account.Id, code, email = account.Email
            }, Request.Scheme);
            if (confirmationLink is not null)
                await emailSender.SendAsync(account.Email!, localizer["Account.ConfirmationSubject"], confirmationLink);
            else
                throw new InvalidOperationException("Could not generate the account confirmation link.");
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not send an administrator confirmation email to {UserId}.", account.Id);
            TempData["UserCreateEmailFailed"] = true;
        }

        TempData["UserCreated"] = true;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("admin/users/{id}/edit")]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(id);
        return user is null ? NotFound() : View(await BuildEditModelAsync(user, ct));
    }

    [HttpPost("admin/users/{id}/edit")]
    public async Task<IActionResult> Edit([FromRoute] string id, UserEditViewModel model, CancellationToken ct)
    {
        return await ModifyAsync(id, async user =>
        {
            if (model.Role is not (AppRoles.User or AppRoles.Administrator))
            {
                ModelState.AddModelError(nameof(UserEditViewModel.Role), localizer["Admin.Users.InvalidRole"]);
                return false;
            }
            var opposite = model.Role == AppRoles.User ? AppRoles.Administrator : AppRoles.User;
            if (!await users.IsInRoleAsync(user, model.Role) && !Check(await users.AddToRoleAsync(user, model.Role)))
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
    public async Task<IActionResult> Delete([FromRoute] string id, [FromForm] bool confirmDelete, CancellationToken ct)
    {
        if (!confirmDelete)
        {
            ModelState.AddModelError(nameof(UserEditViewModel.ConfirmDelete), localizer["Admin.Users.ConfirmRequired"]);
            var invalid = await users.FindByIdAsync(id);
            return invalid is null ? NotFound() : View("Edit", await BuildEditModelAsync(invalid, ct));
        }

        var scheduledAt = DateTime.UtcNow.AddDays(DeletionGracePeriodDays);
        var result = await ModifyAsync(id, async user =>
        {
            if (user.DeletionScheduledAtUtc.HasValue)
            {
                ModelState.AddModelError(string.Empty, localizer["Admin.Users.DeletionAlreadyScheduled"]);
                return false;
            }

            user.DeletionWasLocked = await users.IsLockedOutAsync(user);
            user.DeletionScheduledAtUtc = scheduledAt;
            if (!user.LockoutEnabled && !Check(await users.SetLockoutEnabledAsync(user, true)))
                return false;

            return Check(await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue))
                && Check(await users.UpdateSecurityStampAsync(user));
        }, ct);

        if (result is RedirectToActionResult)
        {
            var target = await users.FindByIdAsync(id);
            if (target?.Email is not null)
            {
                try
                {
                    await emailSender.SendNoticeAsync(target.Email, "Sleeptrack account deletion scheduled",
                        $"<p>Your Sleeptrack account is scheduled for permanent deletion in {DeletionGracePeriodDays} days, on {scheduledAt:yyyy-MM-dd} UTC.</p><p>Votre compte Sleeptrack sera supprimé définitivement dans {DeletionGracePeriodDays} jours, le {scheduledAt:yyyy-MM-dd} UTC.</p>");
                    TempData["DeletionNoticeSent"] = true;
                }
                catch (Exception error)
                {
                    logger.LogError(error, "Could not email account deletion notice to {UserId}.", id);
                    TempData["DeletionNoticeFailed"] = true;
                }
            }
        }

        return result;
    }

    [HttpPost("admin/users/{id}/cancel-deletion")]
    public Task<IActionResult> CancelDeletion([FromRoute] string id, CancellationToken ct) =>
        ModifyAsync(id, async user =>
        {
            if (!user.DeletionScheduledAtUtc.HasValue)
                return false;

            var wasLocked = user.DeletionWasLocked;
            user.DeletionScheduledAtUtc = null;
            user.DeletionWasLocked = false;
            if (!wasLocked && user.LockoutEnabled &&
                !Check(await users.SetLockoutEndDateAsync(user, null)))
                return false;

            return Check(await users.UpdateSecurityStampAsync(user));
        }, ct);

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
            DateOfBirth = user.DateOfBirth,
            Timezone = user.Timezone,
            TargetSleepHours = user.TargetSleepHours,
            Goal = user.Goal,
            CreatedAt = user.CreatedAt,
            Role = await users.IsInRoleAsync(user, AppRoles.Administrator) ? AppRoles.Administrator : AppRoles.User,
            IsLocked = await users.IsLockedOutAsync(user),
            CreditBalance = await credits.GetBalanceAsync(user.Id, ct),
            CanManage = user.Id != users.GetUserId(User),
            DeletionScheduledAtUtc = user.DeletionScheduledAtUtc,
            DeletionDaysRemaining = user.DeletionScheduledAtUtc is { } deletionAt
                ? Math.Max(0, (int)Math.Ceiling((deletionAt - DateTime.UtcNow).TotalDays)) : 0
        };

    private bool Check(IdentityResult result)
    {
        if (!result.Succeeded)
            ModelState.AddModelError(string.Empty, localizer["Admin.Users.SaveError"]);

        return result.Succeeded;
    }
}
