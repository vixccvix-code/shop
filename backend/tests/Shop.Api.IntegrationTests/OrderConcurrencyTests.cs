using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T404's acceptance criterion, verbatim: a hundred orders race for a product with ten in stock, and exactly
/// ten of them may succeed. This is the test that says the stock deduction is atomic rather than hopeful.
/// </summary>
[Collection(ConcurrencyCollection.Name)]
public sealed class OrderConcurrencyTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string City = "شبرا للسباق";
    private readonly WebApplicationFactory<Program> _factory;
    private Guid _productId;
    private Guid _zoneId;

    public OrderConcurrencyTests(ShopApiFactory factory) =>
        // The order endpoint is rate limited in production; a hundred deliberate attempts need room, or the
        // limiter decides the result and the stock rule never gets tested.
        _factory = factory.WithWebHostBuilder(builder => builder.UseSetting("Orders:RateLimit:PermitLimit", "1000"));

    private static ShopDbContext NewContext()
    {
        var builder = new DbContextOptionsBuilder<ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        return new ShopDbContext(builder.Options);
    }

    public async Task InitializeAsync()
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;

        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"race-{Guid.NewGuid():N}"[..20],
            Slug = $"race-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للسباق",
            Price = 100m,
            SalePrice = 100m,
            StockQty = 10,
            LowStockThreshold = 1,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للسباق", null, null, "race")
        };

        var zone = new Shop.Domain.Settings.ShippingZone
        {
            Id = Guid.NewGuid(),
            City = City,
            Fee = 0m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        database.Products.Add(product);
        database.ShippingZones.Add(zone);
        await database.SaveChangesAsync();

        _productId = product.Id;
        _zoneId = zone.Id;
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.Orders.Where(order => order.CustomerPhone == "01100000099").ExecuteDeleteAsync();
        await database.Products.Where(product => product.Id == _productId).ExecuteDeleteAsync();
        await database.ShippingZones.Where(zone => zone.Id == _zoneId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task A_hundred_orders_race_for_ten_units_and_only_ten_win()
    {
        var client = _factory.CreateClient();

        var attempts = Enumerable.Range(0, 100).Select(async index =>
        {
            var response = await client.PostAsJsonAsync("/api/v1/orders", new
            {
                customer = new { name = $"مشتري {index}", phone = "01100000099", email = (string?)null },
                address = new { city = City, area = (string?)null, line = "١ شارع السباق" },
                notes = (string?)null,
                couponCode = (string?)null,
                items = new[] { new { productId = _productId, quantity = 1 } }
            });

            return response.StatusCode;
        });

        var results = await Task.WhenAll(attempts);

        var created = results.Count(status => status == HttpStatusCode.Created);
        var refused = results.Count(status => status == HttpStatusCode.Conflict);

        // The breakdown travels with the assertion: on a loaded machine a request can fail for reasons that
        // have nothing to do with stock, and the counts are what say which happened.
        var breakdown = string.Join(", ", results.GroupBy(status => (int)status).OrderBy(group => group.Key).Select(group => $"{group.Key}×{group.Count()}"));

        Assert.True(created == 10, $"expected ten created orders, got {created}. Statuses: {breakdown}");
        Assert.True(refused == 90, $"expected ninety refusals, got {refused}. Statuses: {breakdown}");

        await using var database = NewContext();
        var stock = await database.Products.Where(product => product.Id == _productId).Select(product => product.StockQty).FirstAsync();
        // Counted through this run's own product rather than by the phone number: a run killed before its
        // cleanup leaves rows with that number behind, and then this test measures the leftovers instead of
        // the race. The product is fresh every run, so its order items are this run's orders.
        var orders = await database.OrderItems.CountAsync(item => item.ProductId == _productId);

        // Ten orders, ten units gone, and no stock below zero.
        Assert.Equal(0, stock);
        Assert.Equal(10, orders);
    }
}
