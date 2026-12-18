using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Identity;

namespace Shop.Api.IntegrationTests;

/// <summary>T104: the admin product endpoints as 08 describes them, over HTTP with a real token.</summary>
public sealed class AdminProductsEndpointTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string AdminEmail = "t104-admin@shop.local";
    private const string AdminPassword = "T104-Passw0rd!";

    private readonly ShopApiFactory _factory;

    private readonly List<Guid> _created = [];

    public AdminProductsEndpointTests(ShopApiFactory factory) => _factory = factory;

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>Leaves the database as it found it: a test that seeds rows must remove them again.</summary>
    public async Task DisposeAsync()
    {
        if (_created.Count == 0)
        {
            return;
        }

        var builder = new DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        await using var database = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
        await database.Products.Where(product => _created.Contains(product.Id)).ExecuteDeleteAsync();
        // Only the categories this instance created. A prefix match here deletes categories that other test
        // classes are using right now, and the product they are creating then fails on a category that no
        // longer exists — which is what made this test fail in one full run out of ten and pass alone.
        await database.Categories.Where(category => _createdCategories.Contains(category.Id)).ExecuteDeleteAsync();
    }

    private Guid _categoryId;

    private readonly List<Guid> _createdCategories = [];

    private static object ProductBody(decimal price, decimal? percent, string? sku, Guid categoryId) => new
    {
        sku = sku ?? $"t104-{Guid.NewGuid():N}"[..20],
        nameAr = "تي شيرت قطن",
        nameEn = "Cotton tee",
        slug = $"t104-{Guid.NewGuid():N}"[..20],
        price,
        discount = percent is null ? null : new { type = "percent", value = percent.Value, startsAt = (DateTime?)null, endsAt = (DateTime?)null },
        stockQty = 12,
        lowStockThreshold = 3,
        status = "draft",
        categoryIds = new[] { categoryId },
        primaryCategoryId = (Guid?)null,
        tagIds = Array.Empty<Guid>(),
        specifications = Array.Empty<object>()
    };

    private async Task<Guid> EnsureCategoryAsync()
    {
        if (_categoryId != Guid.Empty)
        {
            return _categoryId;
        }

        var builder = new DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        await using var database = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
        var now = DateTimeOffset.UtcNow;
        var category = new Shop.Domain.Catalog.Category
        {
            Id = Guid.NewGuid(),
            NameAr = "قسم اختبار T104",
            Slug = $"t104-cat-{Guid.NewGuid():N}"[..24],
            CreatedAt = now,
            UpdatedAt = now
        };

        database.Categories.Add(category);
        await database.SaveChangesAsync();

        _categoryId = category.Id;
        _createdCategories.Add(category.Id);
        return _categoryId;
    }

    private async Task<HttpClient> AdminClientAsync()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            if (await users.FindByEmailAsync(AdminEmail) is null)
            {
                var now = DateTimeOffset.UtcNow;
                var user = new AppUser
                {
                    Id = Guid.NewGuid(),
                    UserName = AdminEmail,
                    Email = AdminEmail,
                    EmailConfirmed = true,
                    CreatedAt = now,
                    UpdatedAt = now
                };

                await users.CreateAsync(user, AdminPassword);
                await users.AddToRoleAsync(user, SeedData.Admin);
            }
        }

        var client = _factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });
        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());

        return client;
    }

    [Fact]
    public async Task The_admin_routes_refuse_an_anonymous_caller()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/admin/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_product_can_be_created_read_repriced_republished_and_deleted()
    {
        var client = await AdminClientAsync();

        var categoryId = await EnsureCategoryAsync();
        var created = await client.PostAsJsonAsync("/api/v1/admin/products", ProductBody(69m, 35m, null, categoryId));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = createdBody.GetProperty("id").GetGuid();
        _created.Add(id);

        var read = await client.GetAsync($"/api/v1/admin/products/{id}");

        if (read.StatusCode != HttpStatusCode.OK)
        {
            // The decisive fact: is the row there at the moment the read says it is not? If it is, the read is
            // filtering or caching it away; if it is not, the create's work was not visible to the next request.
            var builder = new DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
                .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
                .UseSnakeCaseNamingConvention();

            await using var probe = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);
            var row = await probe.Products.AsNoTracking().FirstOrDefaultAsync(product => product.Id == id);
            var body = await read.Content.ReadAsStringAsync();

            Assert.Fail(
                $"created 201 for {id} and the read answered {(int)read.StatusCode}. "
                + $"Database: {probe.Database.GetDbConnection().Database}, products in the table: {await probe.Products.CountAsync()}. "
                + $"Row in the database: {(row is null ? "absent" : $"present, status={row.Status}, is_deleted={row.IsDeleted}, stock={row.StockQty}, slug={row.Slug}")}. "
                + $"Response body: {body}");
        }

        var detail = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(69m, detail.GetProperty("price").GetDecimal());
        Assert.Equal(44.85m, detail.GetProperty("salePrice").GetDecimal());
        Assert.Equal(35, detail.GetProperty("discountPercent").GetInt32());

        var repriced = await client.PatchAsJsonAsync(
            $"/api/v1/admin/products/{id}/price",
            new { price = 100m, discount = new { type = "fixed", value = 10m, startsAt = (DateTime?)null, endsAt = (DateTime?)null } });
        Assert.Equal(HttpStatusCode.NoContent, repriced.StatusCode);

        var afterPrice = await (await client.GetAsync($"/api/v1/admin/products/{id}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(90m, afterPrice.GetProperty("salePrice").GetDecimal());

        var published = await client.PatchAsJsonAsync($"/api/v1/admin/products/{id}/status", new { status = "published" });
        Assert.Equal(HttpStatusCode.NoContent, published.StatusCode);

        var afterStatusResponse = await client.GetAsync($"/api/v1/admin/products/{id}");
        var afterStatus = await afterStatusResponse.Content.ReadFromJsonAsync<JsonElement>();
        // Asserted before the body is read: a problem response also carries a `status` field, but as a number,
        // and reading it as a string threw an exception that hid what actually came back.
        Assert.Equal(HttpStatusCode.OK, afterStatusResponse.StatusCode);
        Assert.Equal("published", afterStatus.GetProperty("status").GetString()!.ToLowerInvariant());

        var deleted = await client.DeleteAsync($"/api/v1/admin/products/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var afterDelete = await client.GetAsync($"/api/v1/admin/products/{id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
        var problem = await afterDelete.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("product.not_found", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_discount_over_one_hundred_percent_is_a_400_with_the_field_errors()
    {
        var client = await AdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/admin/products", ProductBody(69m, 150m, null, await EnsureCategoryAsync()));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").EnumerateObject().Any());
    }

    [Fact]
    public async Task A_duplicate_sku_is_a_409()
    {
        var client = await AdminClientAsync();
        var sku = $"t104-dup-{Guid.NewGuid():N}"[..20];

        var categoryId = await EnsureCategoryAsync();
        var first = await client.PostAsJsonAsync("/api/v1/admin/products", ProductBody(69m, 35m, sku, categoryId));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        _created.Add((await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());

        var second = await client.PostAsJsonAsync("/api/v1/admin/products", ProductBody(69m, 35m, sku, categoryId));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("product.sku_taken", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_list_answers_with_a_page_and_the_total()
    {
        var client = await AdminClientAsync();
        await client.PostAsJsonAsync("/api/v1/admin/products", ProductBody(69m, 35m, null, await EnsureCategoryAsync()));

        var response = await client.GetAsync("/api/v1/admin/products?page=1&pageSize=5&sort=price_asc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(5, page.GetProperty("pageSize").GetInt32());
        Assert.True(page.GetProperty("total").GetInt32() >= 1);
        Assert.True(page.GetProperty("items").GetArrayLength() >= 1);
    }
}
