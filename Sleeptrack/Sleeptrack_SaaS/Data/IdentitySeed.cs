using Microsoft.AspNetCore.Identity;
using Sleeptrack_SaaS.Models.Entities;

namespace Sleeptrack_SaaS.Data;

public static class IdentitySeed
{
    public static async Task RunAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Administrator", "User" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Le compte admin vient des secrets, jamais du dépôt.
        var config = services.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        if (await userManager.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DateOfBirth = new DateTime(2000, 1, 1),
                Timezone = "America/Toronto"
            };
            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded) await userManager.AddToRoleAsync(admin, "Administrator");
        }
    }
}
