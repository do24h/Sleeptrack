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
            if (await roleManager.RoleExistsAsync(role)) continue;

            var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
            EnsureSucceeded(roleResult, $"create role {role}");
        }

        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Aucun compte administrateur initialisé. Configurez Admin:Email et Admin:Password.");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        var accountWasCreated = false;

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DateOfBirth = new DateTime(2000, 1, 1),
                Timezone = "America/Toronto"
            };

            var createResult = await userManager.CreateAsync(admin, password);
            EnsureSucceeded(createResult, "create administrator account");
            accountWasCreated = true;
        }
        if (!admin.EmailConfirmed)
        {
            admin.EmailConfirmed = true;
            EnsureSucceeded(await userManager.UpdateAsync(admin), "confirm administrator email");
        }

        var alreadyAdministrator = await userManager.IsInRoleAsync(admin, AppRoles.Administrator);
        if (!alreadyAdministrator)
        {
            // Un compte explicitement désigné par la configuration est promu.
            // À cette seule promotion, aligner son mot de passe avec le secret configuré.
            if (!accountWasCreated)
            {
                var resetToken = await userManager.GeneratePasswordResetTokenAsync(admin);
                EnsureSucceeded(await userManager.ResetPasswordAsync(admin, resetToken, password), "set administrator password");
            }

            EnsureSucceeded(await userManager.AddToRoleAsync(admin, AppRoles.Administrator), "assign administrator role");
        }

        if (await userManager.IsInRoleAsync(admin, AppRoles.User))
            EnsureSucceeded(await userManager.RemoveFromRoleAsync(admin, AppRoles.User), "remove regular user role from administrator");

    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Impossible de {operation} : {string.Join("; ", result.Errors.Select(error => error.Description))}");
    }
}
