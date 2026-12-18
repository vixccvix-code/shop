using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shop.Infrastructure.Identity;

/// <summary>
/// Creates the first admin account from configuration. The password never lives in the repo:
/// it comes from Seed:AdminPassword (env var SEED_ADMIN_PASSWORD). Without it the seeder logs
/// a warning and does nothing, so a missing password can never silently create a weak account.
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger, CancellationToken cancellationToken = default)
    {
        var email = configuration["Seed:AdminEmail"] ?? "admin@shop.local";
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminPassword is not set, so no admin user was created. Set SEED_ADMIN_PASSWORD to seed one.");
            return;
        }

        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            logger.LogInformation("Admin user {Email} already exists.", email);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            logger.LogError("Could not create the admin user {Email}: {Errors}", email, string.Join("; ", created.Errors.Select(e => e.Description)));
            return;
        }

        var inRole = await userManager.AddToRoleAsync(user, SeedData.Admin);
        if (!inRole.Succeeded)
        {
            logger.LogError("Could not add {Email} to the Admin role: {Errors}", email, string.Join("; ", inRole.Errors.Select(e => e.Description)));
            return;
        }

        logger.LogInformation("Seeded admin user {Email} in role {Role}.", email, SeedData.Admin);
    }
}
