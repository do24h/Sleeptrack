using Microsoft.AspNetCore.Identity;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Data;

public static class IdentitySeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AppRoles.Administrator, AppRoles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), $"create role {role}");
        }

        // Le compte admin vient des secrets, jamais du dépôt.
        var config = services.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(email) is null)
        {
            var db = services.GetRequiredService<AppDbContext>();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DateOfBirth = new DateTime(2000, 1, 1),
                Timezone = "America/Toronto"
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password), "create administrator");
            EnsureSucceeded(await userManager.AddToRoleAsync(admin, AppRoles.Administrator), "assign administrator role");
            await transaction.CommitAsync();
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not {operation}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
    }
}
