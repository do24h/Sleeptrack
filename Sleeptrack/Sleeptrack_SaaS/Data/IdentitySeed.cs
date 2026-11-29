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
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException($"Impossible de créer le rôle {role} : {string.Join("; ", roleResult.Errors.Select(e => e.Description))}");
            }
        }

        // Le compte admin vient des secrets, jamais du dépôt.
        var config = services.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        var isExistingAccount = admin is not null;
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
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Impossible de créer le compte admin : {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }

        // Une adresse explicitement configurée comme Admin est confirmée au bootstrap.
        if (!admin.EmailConfirmed)
        {
            admin.EmailConfirmed = true;
            var updateResult = await userManager.UpdateAsync(admin);
            if (!updateResult.Succeeded)
                throw new InvalidOperationException($"Impossible de confirmer le compte admin : {string.Join("; ", updateResult.Errors.Select(e => e.Description))}");
        }
        var alreadyAdministrator = await userManager.IsInRoleAsync(admin, "Administrator");
        if (isExistingAccount && !alreadyAdministrator)
        {
            // Lors de la promotion initiale seulement, synchroniser le mot de passe avec le secret Admin.
            var resetToken = await userManager.GeneratePasswordResetTokenAsync(admin);
            var passwordResult = await userManager.ResetPasswordAsync(admin, resetToken, password);
            if (!passwordResult.Succeeded)
                throw new InvalidOperationException($"Impossible de réinitialiser le mot de passe admin : {string.Join("; ", passwordResult.Errors.Select(e => e.Description))}");
        }
        if (!alreadyAdministrator)
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Administrator");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Impossible d'attribuer le rôle admin : {string.Join("; ", roleResult.Errors.Select(e => e.Description))}");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not {operation}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
    }
}
