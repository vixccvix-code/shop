using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>T112: every successful admin mutation leaves a row in 07's audit_logs.</summary>
public sealed class AuditLogTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly string _slug = $"audit-{Guid.NewGuid():N}"[..24];

    public AuditLogTests(ShopApiFactory factory) => _factory = factory;

    private static ShopDbContext NewContext()
    {
        var builder = new DbContextOptionsBuilder<ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        return new ShopDbContext(builder.Options);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.AuditLogs.Where(log => log.EntityId == _slug || log.EntityId == "audit-test").ExecuteDeleteAsync();
        await database.Categories.Where(category => category.Slug == _slug).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task A_create_is_recorded_with_its_actor_entity_and_body()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var created = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            parentId = (Guid?)null,
            nameAr = "قسم للسجل",
            nameEn = "Audit category",
            slug = _slug,
            showInMenu = true,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        await using var database = NewContext();
        var log = await database.AuditLogs
            .Where(row => row.Entity == "categories" && row.Action == "create")
            .OrderByDescending(row => row.Id)
            .FirstAsync();

        Assert.NotNull(log.UserId);
        Assert.Contains(_slug, log.Changes);
        Assert.True(log.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-5));
        // The IP comes from the connection; a test host has none, so it is allowed to be null.
        Assert.True(log.Ip is null || log.Ip.Length > 0);
    }

    [Fact]
    public async Task A_refused_request_is_not_recorded()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // The slug has to exist before a duplicate can be refused.
        var first = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            parentId = (Guid?)null,
            nameAr = "قسم للسجل",
            slug = _slug,
            showInMenu = true,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        // A duplicate slug is a refusal the handler makes, so it exercises the same path a validation
        // failure would: the request did not change anything, so nothing may be logged.
        var refused = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            parentId = (Guid?)null,
            nameAr = "قسم مكرر",
            slug = _slug,
            showInMenu = true,
            isActive = true
        });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        // The count is scoped to this test's own slug rather than to the whole table: test classes run in
        // parallel, so another class's admin mutation would move a global count between the two reads and
        // fail this assertion for a reason that has nothing to do with refusals.
        await using var after = NewContext();
        var categoryChanges = await after.AuditLogs
            .Where(log => log.Entity == "categories")
            .Select(log => log.Changes)
            .ToListAsync();

        // changes is jsonb, so the substring match happens here rather than in SQL.
        // A mutation with no body (a DELETE) has a null changes column, so the match has to survive it.
        Assert.Equal(1, categoryChanges.Count(changes => changes?.Contains(_slug) == true));
    }

    /// <summary>
    /// The audit row is written by middleware after the handler has run, so the client can observe the response
    /// before the row lands. Waiting for it is what the row's own guarantee is: eventually, not before the reply.
    /// </summary>
    private static async Task<Shop.Domain.System.AuditLog> WaitForAuditRowAsync(Func<ShopDbContext, Task<Shop.Domain.System.AuditLog?>> read)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            await using var database = NewContext();
            var row = await read(database);

            if (row is not null)
            {
                return row;
            }

            await Task.Delay(100);
        }

        throw new InvalidOperationException("the audit row never appeared");
    }

    [Fact]
    public async Task A_status_change_is_recorded_as_such()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var category = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            parentId = (Guid?)null,
            nameAr = "قسم للسجل",
            nameEn = "Audit category",
            slug = $"{_slug}-2",
            showInMenu = true,
            isActive = true
        });

        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var product = await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId));
        var productId = (await product.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var published = await client.PatchAsJsonAsync($"/api/v1/admin/products/{productId}/status", new { status = "published" });
        Assert.Equal(HttpStatusCode.NoContent, published.StatusCode);

        var log = await WaitForAuditRowAsync(async database =>
            await database.AuditLogs
                .Where(row => row.Entity == "products" && row.EntityId == productId.ToString())
                .OrderByDescending(row => row.Id)
                .FirstOrDefaultAsync());

        Assert.Equal("status_change", log.Action);

        // Cleanup of the product this test created.
        await using var cleanup = NewContext();
        await cleanup.Products.Where(row => row.Id == productId).ExecuteDeleteAsync();
        await cleanup.Categories.Where(row => row.Slug == $"{_slug}-2").ExecuteDeleteAsync();
        await cleanup.AuditLogs.Where(row => row.EntityId == productId.ToString()).ExecuteDeleteAsync();
    }
}
