using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Identity;

namespace Shop.Api.IntegrationTests;

/// <summary>Creates (or reuses) an admin account and returns a client carrying its bearer token.</summary>
public static class AdminApiClient
{
    public const string Email = "t104-admin@shop.local";
    public const string Password = "T104-Passw0rd!";

    public static async Task<HttpClient> CreateAsync(ShopApiFactory factory)
    {
        using (var scope = factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            if (await users.FindByEmailAsync(Email) is null)
            {
                var now = DateTimeOffset.UtcNow;
                var user = new AppUser
                {
                    Id = Guid.NewGuid(),
                    UserName = Email,
                    Email = Email,
                    EmailConfirmed = true,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await users.CreateAsync(user, Password);
                await users.AddToRoleAsync(user, SeedData.Admin);
            }
        }

        var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = Email, password = Password });
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());

        return client;
    }

    public static object CategoryBody(string? slug = null, Guid? parentId = null) => new
    {
        parentId,
        nameAr = "قسم",
        nameEn = "Category",
        slug = slug ?? $"t104-cat-{Guid.NewGuid():N}"[..24],
        imageUrl = (string?)null,
        icon = (string?)null,
        showInMenu = true,
        isActive = true,
        seoTitle = (string?)null,
        seoDescription = (string?)null
    };

    public static object ProductBody(Guid categoryId, int stockQty = 10) => new
    {
        sku = $"t104-{Guid.NewGuid():N}"[..20],
        nameAr = "منتج مخزون",
        slug = $"t104-{Guid.NewGuid():N}"[..20],
        price = 50m,
        discount = (object?)null,
        stockQty,
        lowStockThreshold = 2,
        status = "draft",
        categoryIds = new[] { categoryId },
        primaryCategoryId = (Guid?)null,
        tagIds = Array.Empty<Guid>(),
        specifications = Array.Empty<object>()
    };
}
