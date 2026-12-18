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
    private readonly List<Guid> _createdCategories = [];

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
        await database.Categories.Where(category => _createdCategories.Contains(category.Id)).ExecuteDeleteAsync();
    }

    private async Task<Guid> SeedProductAsync(bool published, string? slug = null, string name = "تي شيرت للعرض")
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"pub-{Guid.NewGuid():N}"[..20],
            Slug = slug ?? _slug,
            NameAr = name,
            Price = 200m,
            SalePrice = 160m,
            DiscountType = Shop.Domain.Catalog.DiscountType.Percent,
            DiscountValue = 20m,
            StockQty = 3,
            LowStockThreshold = 5,
            Status = published ? Shop.Domain.Catalog.ProductStatus.Published : Shop.Domain.Catalog.ProductStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build(name, null, null, "pub")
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

        // Found by slug rather than taken as the first item: the list is shared with every other test class
        // running in parallel, and one of them can legitimately sort ahead of this product.
        var card = items.EnumerateArray().FirstOrDefault(item => item.GetProperty("slug").GetString() == _slug);
        Assert.NotEqual(JsonValueKind.Undefined, card.ValueKind);
        Assert.Equal(160m, card.GetProperty("salePrice").GetDecimal());
        Assert.Equal("low", card.GetProperty("stockStatus").GetString());

        // 08: the facets travel with the list, not in a second request.
        var facets = body.GetProperty("facets");
        Assert.True(facets.GetProperty("total").GetInt32() >= 1);
        Assert.True(facets.GetProperty("inStock").GetInt32() >= 1);
        Assert.True(facets.GetProperty("minPrice").GetDecimal() <= facets.GetProperty("maxPrice").GetDecimal());
    }

    [Fact]
    public async Task The_product_read_carries_similar_products_from_its_category()
    {
        var categoryId = await SeedCategoryWithTwoProductsAsync();

        var response = await _factory.CreateClient().GetAsync($"/api/v1/products/{_slug}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var related = body.GetProperty("related");

        // 08 asks for similar products; the sibling in the same category is one, and the product itself never is.
        Assert.True(related.GetArrayLength() >= 1);
        Assert.DoesNotContain(_slug, related.EnumerateArray().Select(item => item.GetProperty("slug").GetString()));
        Assert.Contains(categoryId, body.GetProperty("categoryIds").EnumerateArray().Select(item => item.GetGuid()));
    }

    private async Task<Guid> SeedCategoryWithTwoProductsAsync()
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var category = new Shop.Domain.Catalog.Category
        {
            Id = Guid.NewGuid(),
            NameAr = "قسم للمشابهة",
            Slug = $"cat-{Guid.NewGuid():N}"[..18],
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        database.Categories.Add(category);

        foreach (var slug in new[] { _slug, $"{_slug}-b" })
        {
            var product = new Shop.Domain.Catalog.Product
            {
                Id = Guid.NewGuid(),
                Sku = $"sim-{Guid.NewGuid():N}"[..20],
                Slug = slug,
                NameAr = "منتج مشابه",
                Price = 100m,
                SalePrice = 100m,
                StockQty = 5,
                Status = Shop.Domain.Catalog.ProductStatus.Published,
                CreatedAt = now,
                UpdatedAt = now,
                SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج مشابه", null, null, slug)
            };

            product.Categories.Add(new Shop.Domain.Catalog.ProductCategory { ProductId = product.Id, CategoryId = category.Id, IsPrimary = true });
            database.Products.Add(product);
            _created.Add(product.Id);
        }

        await database.SaveChangesAsync();
        _createdCategories.Add(category.Id);

        return category.Id;
    }

    [Fact]
    public async Task A_search_is_ordered_by_trigram_similarity()
    {
        await SeedProductAsync(published: true, slug: $"{_slug}-a", name: "تي شيرت قطن أبيض");
        await SeedProductAsync(published: true, slug: $"{_slug}-b", name: "تي شيرت قطن أبيض بأكمام طويلة مطرز");

        var body = await (await _factory.CreateClient().GetAsync("/api/v1/products?q=تي شيرت قطن أبيض")).Content.ReadFromJsonAsync<JsonElement>();
        var apiOrder = body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("slug").GetString()!).ToList();

        // The order is checked against PostgreSQL's own similarity, rather than against a guess about
        // which name "looks" closer: the API must agree with the measure it says it ranks by.
        await using var database = NewContext();
        // Every published product the same filter matches, not only the seeded ones: the sample data in
        // this database matches the term too, and it is part of the order the API returns.
        var expected = await database.Products
            .Where(product => !product.IsDeleted && product.Status == Shop.Domain.Catalog.ProductStatus.Published)
            .Where(product => product.SearchText.Contains("تي شيرت قطن ابيض"))
            .OrderByDescending(product => EF.Functions.TrigramsSimilarity(product.SearchText, "تي شيرت قطن ابيض"))
            .ThenByDescending(product => product.CreatedAt)
            .Select(product => product.Slug)
            .ToListAsync();

        Assert.Equal(expected, apiOrder);
    }

    [Fact]
    public async Task The_normalised_forms_of_a_word_find_the_same_products()
    {
        // BR-6: أ/ا and ة/ه are the same word to the search, which is what the shared vectors encode.
        await SeedProductAsync(published: true, name: "مدرسة الأطفال");

        var withAlef = await (await _factory.CreateClient().GetAsync("/api/v1/products?q=مدرسة")).Content.ReadFromJsonAsync<JsonElement>();
        var withHa = await (await _factory.CreateClient().GetAsync("/api/v1/products?q=مدرسه")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(withAlef.GetProperty("total").GetInt32() >= 1);
        Assert.Equal(withAlef.GetProperty("total").GetInt32(), withHa.GetProperty("total").GetInt32());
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
