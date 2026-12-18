using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>T401: the cart lives on the client, and the API re-prices it and reports what moved.</summary>
public sealed class CartValidationTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _created = [];

    public CartValidationTests(ShopApiFactory factory) => _factory = factory;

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

    private async Task<Guid> SeedAsync(int stock, decimal price, decimal salePrice, bool published = true)
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"cart-{Guid.NewGuid():N}"[..20],
            Slug = $"cart-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للسلة",
            Price = price,
            SalePrice = salePrice,
            StockQty = stock,
            LowStockThreshold = 2,
            Status = published ? Shop.Domain.Catalog.ProductStatus.Published : Shop.Domain.Catalog.ProductStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للسلة", null, null, "cart")
        };

        database.Products.Add(product);
        await database.SaveChangesAsync();
        _created.Add(product.Id);

        return product.Id;
    }

    [Fact]
    public async Task The_cart_is_repriced_with_the_current_sale_price_and_totals()
    {
        var id = await SeedAsync(stock: 10, price: 500m, salePrice: 400m);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/cart/validate", new[] { new { productId = id, qty = 2 } });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var line = body.GetProperty("lines")[0];

        Assert.Equal(400m, line.GetProperty("salePrice").GetDecimal());
        Assert.Equal(800m, line.GetProperty("lineTotal").GetDecimal());
        Assert.Equal(1000m, body.GetProperty("subtotal").GetDecimal());
        Assert.Equal(200m, body.GetProperty("discountTotal").GetDecimal());
        Assert.Equal(2, body.GetProperty("itemCount").GetInt32());
    }

    [Fact]
    public async Task A_quantity_beyond_stock_is_reduced_and_says_so()
    {
        var id = await SeedAsync(stock: 3, price: 100m, salePrice: 100m);

        var body = await (await _factory.CreateClient().PostAsJsonAsync("/api/v1/cart/validate", new[] { new { productId = id, qty = 7 } }))
            .Content.ReadFromJsonAsync<JsonElement>();

        var line = body.GetProperty("lines")[0];
        Assert.Equal(3, line.GetProperty("qty").GetInt32());
        Assert.Equal("cart.qty_reduced_to_stock", line.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task An_unpublished_product_is_removed_from_the_cart()
    {
        var id = await SeedAsync(stock: 5, price: 100m, salePrice: 100m, published: false);

        var body = await (await _factory.CreateClient().PostAsJsonAsync("/api/v1/cart/validate", new[] { new { productId = id, qty = 1 } }))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0, body.GetProperty("lines").GetArrayLength());
        Assert.Equal(id, body.GetProperty("removedProductIds")[0].GetGuid());
    }

    [Fact]
    public async Task An_out_of_stock_product_stays_in_the_cart_with_a_problem()
    {
        var id = await SeedAsync(stock: 0, price: 100m, salePrice: 100m);

        var body = await (await _factory.CreateClient().PostAsJsonAsync("/api/v1/cart/validate", new[] { new { productId = id, qty = 1 } }))
            .Content.ReadFromJsonAsync<JsonElement>();

        var line = body.GetProperty("lines")[0];
        Assert.False(line.GetProperty("inStock").GetBoolean());
        Assert.Equal("cart.out_of_stock", line.GetProperty("problem").GetString());
    }
}
