using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Data;

public static class IdentitySeed
{
    private const string DevelopmentAdminEmail = "admin@sleeptrack.app";
    private const string PasswordAlphabet = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789!@$%*-_";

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
        var environment = services.GetRequiredService<IWebHostEnvironment>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeed");
        var configuredEmail = configuration["Admin:Email"];
        var configuredPassword = configuration["Admin:Password"];

        // En développement, créer un compte de test dédié plutôt que promouvoir
        // un compte utilisateur existant ou livrer un mot de passe fixe dans Git.
        var useDevelopmentAccount = environment.IsDevelopment()
            && string.IsNullOrWhiteSpace(configuredEmail)
            && string.IsNullOrWhiteSpace(configuredPassword);
        var email = useDevelopmentAccount ? DevelopmentAdminEmail : configuredEmail;
        var password = useDevelopmentAccount ? GeneratePassword() : configuredPassword;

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
        else if (useDevelopmentAccount && !await userManager.IsInRoleAsync(admin, AppRoles.Administrator))
        {
            throw new InvalidOperationException(
                $"Le compte {email} existe déjà sans rôle administrateur. Il n'a pas été promu automatiquement; configurez Admin:Email et Admin:Password pour choisir explicitement le compte admin.");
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

        if (useDevelopmentAccount && accountWasCreated)
        {
            Console.WriteLine();
            Console.WriteLine("Compte administrateur Sleeptrack créé pour le développement :");
            Console.WriteLine($"Courriel : {email}");
            Console.WriteLine($"Mot de passe initial (affiché une seule fois) : {password}");
            Console.WriteLine("Changez ce mot de passe après la première connexion.");
            Console.WriteLine();
        }
    }

    private static string GeneratePassword()
    {
        // Include all character classes required by ASP.NET Identity's default policy.
        var characters = new char[24];
        characters[0] = "abcdefghijkmnopqrstuvwxyz"[RandomNumberGenerator.GetInt32(25)];
        characters[1] = "ABCDEFGHJKLMNPQRSTUVWXYZ"[RandomNumberGenerator.GetInt32(24)];
        characters[2] = "23456789"[RandomNumberGenerator.GetInt32(8)];
        characters[3] = "!@$%*-_"[RandomNumberGenerator.GetInt32(7)];
        for (var i = 4; i < characters.Length; i++)
            characters[i] = PasswordAlphabet[RandomNumberGenerator.GetInt32(PasswordAlphabet.Length)];

        for (var i = characters.Length - 1; i > 0; i--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(i + 1);
            (characters[i], characters[swapIndex]) = (characters[swapIndex], characters[i]);
        }

        return new string(characters);
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Impossible de {operation} : {string.Join("; ", result.Errors.Select(error => error.Description))}");
    }
}
