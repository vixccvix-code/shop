using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Shop.Api.IntegrationTests;

/// <summary>T104: categories, brands, tags and inventory over HTTP, against the real database.</summary>
public sealed class AdminCatalogEndpointTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;

    public AdminCatalogEndpointTests(ShopApiFactory factory) => _factory = factory;

    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>
    /// Everything these tests create carries a t104- marker, so the cleanup is one sweep rather than
    /// bookkeeping per test. The admin must not fill up with test rows.
    /// </summary>
    public async Task DisposeAsync()
    {
        var builder = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<Shop.Infrastructure.Persistence.ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, Shop.Infrastructure.Persistence.ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        await using var database = new Shop.Infrastructure.Persistence.ShopDbContext(builder.Options);

        await database.Database.ExecuteSqlRawAsync("DELETE FROM products WHERE sku LIKE 't104-%'");
        await database.Database.ExecuteSqlRawAsync("DELETE FROM categories WHERE slug LIKE 't104-cat-%'");
        await database.Database.ExecuteSqlRawAsync("DELETE FROM brands WHERE slug LIKE 't104-brand-%'");
        await database.Database.ExecuteSqlRawAsync("DELETE FROM tags WHERE code LIKE 't104-%'");
    }

    private static async Task<Guid> IdOf(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task The_category_tree_nests_children_under_their_parent()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var parent = await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody());
        Assert.Equal(HttpStatusCode.Created, parent.StatusCode);
        var parentId = await IdOf(parent);

        var child = await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody(parentId: parentId));
        Assert.Equal(HttpStatusCode.Created, child.StatusCode);
        var childId = await IdOf(child);

        var tree = await (await client.GetAsync("/api/v1/admin/categories")).Content.ReadFromJsonAsync<JsonElement>();
        var parentNode = tree.EnumerateArray().Single(node => node.GetProperty("id").GetGuid() == parentId);
        var children = parentNode.GetProperty("children").EnumerateArray().ToList();

        Assert.Contains(children, node => node.GetProperty("id").GetGuid() == childId);
    }

    [Fact]
    public async Task Reordering_moves_a_category_and_its_sort_order()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var first = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));
        var second = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));

        var reorder = await client.PutAsJsonAsync(
            "/api/v1/admin/categories/reorder",
            new { positions = new[] { new { id = first, parentId = (Guid?)null, sortOrder = 5 }, new { id = second, parentId = (Guid?)null, sortOrder = 1 } } });

        Assert.Equal(HttpStatusCode.NoContent, reorder.StatusCode);

        var tree = await (await client.GetAsync("/api/v1/admin/categories")).Content.ReadFromJsonAsync<JsonElement>();
        var nodes = tree.EnumerateArray().Where(node => node.GetProperty("id").GetGuid() == first || node.GetProperty("id").GetGuid() == second).ToList();

        Assert.Equal(second, nodes[0].GetProperty("id").GetGuid());
        Assert.Equal(1, nodes[0].GetProperty("sortOrder").GetInt32());
    }

    [Fact]
    public async Task A_brand_round_trips_and_a_duplicate_slug_is_409()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var slug = $"t104-brand-{Guid.NewGuid():N}"[..24];
        var body = new { nameAr = "ماركة", nameEn = "Brand", slug, logoUrl = (string?)null, isActive = true };

        var created = await client.PostAsJsonAsync("/api/v1/admin/brands", body);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/v1/admin/brands", body);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("brand.slug_taken", problem.GetProperty("code").GetString());

        var list = await (await client.GetAsync("/api/v1/admin/brands")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(list.EnumerateArray(), brand => brand.GetProperty("slug").GetString() == slug);
    }

    [Fact]
    public async Task A_tag_can_be_created_and_deleted()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var code = $"t104-{Guid.NewGuid():N}"[..20];

        var created = await client.PostAsJsonAsync("/api/v1/admin/tags", new { code, nameAr = "وسم", nameEn = "Tag" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = await IdOf(created);

        var list = await (await client.GetAsync("/api/v1/admin/tags")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(list.EnumerateArray(), tag => tag.GetProperty("code").GetString() == code);

        var deleted = await client.DeleteAsync($"/api/v1/admin/tags/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var after = await (await client.GetAsync("/api/v1/admin/tags")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(after.EnumerateArray(), tag => tag.GetProperty("code").GetString() == code);
    }

    [Fact]
    public async Task A_stock_adjustment_writes_the_ledger_and_refuses_to_go_negative()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var categoryId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));
        var productId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId, stockQty: 10)));

        var adjusted = await client.PatchAsJsonAsync(
            $"/api/v1/admin/inventory/{productId}",
            new { delta = -3, setTo = (int?)null, reason = "manual", note = "stock count" });

        Assert.Equal(HttpStatusCode.OK, adjusted.StatusCode);
        var body = await adjusted.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(7, body.GetProperty("stockQty").GetInt32());

        var movements = await (await client.GetAsync($"/api/v1/admin/inventory/{productId}/movements")).Content.ReadFromJsonAsync<JsonElement>();
        var movement = movements.EnumerateArray().Single();
        Assert.Equal(-3, movement.GetProperty("delta").GetInt32());
        Assert.Equal(7, movement.GetProperty("qtyAfter").GetInt32());
        Assert.Equal("manual", movement.GetProperty("reason").GetString()!.ToLowerInvariant());
        Assert.Equal("stock count", movement.GetProperty("note").GetString());

        var tooMuch = await client.PatchAsJsonAsync(
            $"/api/v1/admin/inventory/{productId}",
            new { delta = -100, setTo = (int?)null, reason = "manual", note = (string?)null });

        Assert.Equal(HttpStatusCode.Conflict, tooMuch.StatusCode);
        var problem = await tooMuch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("stock.insufficient", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_bulk_action_publishes_and_reprices_the_selected_products()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var categoryId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));

        var first = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId)));
        var second = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId)));

        var publish = await client.PostAsJsonAsync(
            "/api/v1/admin/products/bulk",
            new { ids = new[] { first, second }, action = "publish", payload = (object?)null });

        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        Assert.Equal(2, (await publish.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("affected").GetInt32());

        var afterPublish = await (await client.GetAsync($"/api/v1/admin/products/{first}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("published", afterPublish.GetProperty("status").GetString()!.ToLowerInvariant());

        // 50.00 becomes 60.00 at +20 percent.
        var reprice = await client.PostAsJsonAsync(
            "/api/v1/admin/products/bulk",
            new { ids = new[] { first, second }, action = "price_percent", payload = new { pricePercent = 20m, categoryId = (Guid?)null } });

        Assert.Equal(HttpStatusCode.OK, reprice.StatusCode);

        var afterReprice = await (await client.GetAsync($"/api/v1/admin/products/{first}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(60m, afterReprice.GetProperty("price").GetDecimal());
        Assert.Equal(60m, afterReprice.GetProperty("salePrice").GetDecimal());
    }

    [Fact]
    public async Task A_bulk_action_with_an_unknown_name_is_a_400()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var response = await client.PostAsJsonAsync(
            "/api/v1/admin/products/bulk",
            new { ids = new[] { Guid.NewGuid() }, action = "explode", payload = (object?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("validation.failed", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_adjustment_with_both_delta_and_setTo_is_refused()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var categoryId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));
        var productId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId)));

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/admin/inventory/{productId}",
            new { delta = 1, setTo = 5, reason = "manual", note = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("stock.invalid_adjustment", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_order_reason_cannot_be_written_by_hand()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var categoryId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/categories", AdminApiClient.CategoryBody()));
        var productId = await IdOf(await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId)));

        var response = await client.PatchAsJsonAsync(
            $"/api/v1/admin/inventory/{productId}",
            new { delta = -1, setTo = (int?)null, reason = "order", note = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("stock.reason_reserved", problem.GetProperty("code").GetString());
    }
}
