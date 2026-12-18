using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>T202: the public catalog reads the storefront needs, with no token.</summary>
public sealed class PublicCatalogTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly string _slug = $"public-{Guid.NewGuid():N}"[..20];
    private readonly List<Guid> _created = [];

    public PublicCatalogTests(ShopApiFactory factory) => _factory = factory;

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
        await database.Products.Where(product => _created.Contains(product.Id)).ExecuteDeleteAsync();
    }

    private async Task<Guid> SeedProductAsync(bool published, string? slug = null)
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"pub-{Guid.NewGuid():N}"[..20],
            Slug = slug ?? _slug,
            NameAr = "تي شيرت للعرض",
            Price = 200m,
            SalePrice = 160m,
            DiscountType = Shop.Domain.Catalog.DiscountType.Percent,
            DiscountValue = 20m,
            StockQty = 3,
            LowStockThreshold = 5,
            Status = published ? Shop.Domain.Catalog.ProductStatus.Published : Shop.Domain.Catalog.ProductStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("تي شيرت للعرض", null, null, "pub")
        };

        database.Products.Add(product);
        await database.SaveChangesAsync();
        _created.Add(product.Id);

        return product.Id;
    }

    [Fact]
    public async Task The_category_tree_is_public()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/categories/tree");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, (await response.Content.ReadFromJsonAsync<JsonElement>()).ValueKind);
    }

    [Fact]
    public async Task A_published_product_is_readable_by_slug()
    {
        await SeedProductAsync(published: true);

        var response = await _factory.CreateClient().GetAsync($"/api/v1/products/{_slug}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("تي شيرت للعرض", body.GetProperty("nameAr").GetString());
        Assert.Equal(160m, body.GetProperty("salePrice").GetDecimal());
        Assert.Equal(20, body.GetProperty("discountPercent").GetInt32());
        Assert.True(body.GetProperty("inStock").GetBoolean());
        // Three left against a threshold of five is the low-stock state the PDP shows.
        Assert.True(body.GetProperty("lowStock").GetBoolean());
    }

    [Fact]
    public async Task The_list_filters_sorts_and_returns_facets()
    {
        await SeedProductAsync(published: true);

        var response = await _factory.CreateClient().GetAsync($"/api/v1/products?q=تي شيرت&sort=price_asc&page=1&pageSize=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = body.GetProperty("items");

        Assert.True(items.GetArrayLength() >= 1);

        var card = items.EnumerateArray().First();
        Assert.Equal(_slug, card.GetProperty("slug").GetString());
        Assert.Equal(160m, card.GetProperty("salePrice").GetDecimal());
        Assert.Equal("low", card.GetProperty("stockStatus").GetString());

        // 08: the facets travel with the list, not in a second request.
        var facets = body.GetProperty("facets");
        Assert.True(facets.GetProperty("total").GetInt32() >= 1);
        Assert.True(facets.GetProperty("inStock").GetInt32() >= 1);
        Assert.True(facets.GetProperty("minPrice").GetDecimal() <= facets.GetProperty("maxPrice").GetDecimal());
    }

    [Fact]
    public async Task A_draft_product_is_not_in_the_public_list()
    {
        await SeedProductAsync(published: false);

        var body = await (await _factory.CreateClient().GetAsync($"/api/v1/products?q={_slug}")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0, body.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task An_unknown_sort_is_refused()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/products?sort=cheapest");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("products.sort_unknown", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task An_unknown_category_slug_is_a_404_and_suggestions_answer_without_one()
    {
        var client = _factory.CreateClient();

        var category = await client.GetAsync($"/api/v1/categories/no-such-{Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.NotFound, category.StatusCode);

        var suggestions = await client.GetAsync("/api/v1/search/suggest?q=تي");
        Assert.Equal(HttpStatusCode.OK, suggestions.StatusCode);
        Assert.Equal(JsonValueKind.Array, (await suggestions.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").ValueKind);
    }

    [Fact]
    public async Task A_draft_product_is_a_404_on_the_storefront()
    {
        await SeedProductAsync(published: false);

        var response = await _factory.CreateClient().GetAsync($"/api/v1/products/{_slug}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("product.not_found", problem.GetProperty("code").GetString());
    }
}
