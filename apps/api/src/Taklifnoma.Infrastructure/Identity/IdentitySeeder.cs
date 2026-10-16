using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Taklifnoma.Domain;

namespace Taklifnoma.Infrastructure.Identity;

public class IdentitySeeder(
    RoleManager<IdentityRole<Guid>> roleManager,
    UserManager<AppUser> userManager,
    IConfiguration configuration,
    ILogger<IdentitySeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        // 1. Ensure required roles exist
        string[] roles = [AppRoles.SuperAdmin, AppRoles.Admin, AppRoles.User];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(role));
                if (roleResult.Succeeded)
                {
                    logger.LogInformation("Role '{Role}' created", role);
                }
                else
                {
                    logger.LogError("Failed to create role '{Role}': {Errors}", role, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        // 2. Seed super-admin only if no users exist in the database
        if (await userManager.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var adminEmail = configuration["Seed:AdminEmail"];
        var adminPassword = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Super-admin seed configuration is missing (Seed:AdminEmail / Seed:AdminPassword). No admin user created.");
            return;
        }

        var adminUser = new AppUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            DisplayName = "Super Admin",
            Locale = AppUser.DefaultLocale,
            EmailConfirmed = true,
            Status = UserStatus.Active
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (result.Succeeded)
        {
            var roleResult = await userManager.AddToRoleAsync(adminUser, AppRoles.SuperAdmin);
            if (roleResult.Succeeded)
            {
                logger.LogInformation("Super-admin user created successfully for {Email}", adminEmail);
            }
            else
            {
                logger.LogError("Failed to add super-admin role to {Email}: {Errors}", adminEmail, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }
        else
        {
            logger.LogError("Failed to create super-admin user {Email}: {Errors}", adminEmail, string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
