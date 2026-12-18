using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Application.Common.Interfaces;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T408: the notification is behind an interface, so these tests replace it and check the two things that
/// matter — that a placed order notifies once, and that a provider which is down cannot cost the order.
/// </summary>
public sealed class NewOrderNotificationTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string City = "شبرا للتنبيهات";
    private readonly WebApplicationFactory<Program> _factory;
    private readonly RecordingNotifier _notifier = new();
    private Guid _productId;
    private Guid _zoneId;
    private Guid _orderId;

    public NewOrderNotificationTests(ShopApiFactory factory)
    {
        // The factory hands back a WebApplicationFactory when it is re-configured, which is all these tests
        // need: the same host with the notifier replaced.
        _factory = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<INewOrderNotifier>(_notifier)));
    }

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
            Sku = $"ntf-{Guid.NewGuid():N}"[..20],
            Slug = $"ntf-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للتنبيه",
            Price = 100m,
            SalePrice = 100m,
            StockQty = 5,
            LowStockThreshold = 1,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للتنبيه", null, null, "ntf")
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
        await database.Orders.Where(order => order.Id == _orderId).ExecuteDeleteAsync();
        await database.Products.Where(product => product.Id == _productId).ExecuteDeleteAsync();
        await database.ShippingZones.Where(zone => zone.Id == _zoneId).ExecuteDeleteAsync();
    }

    private async Task<HttpResponseMessage> PlaceAsync() =>
        await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", new
        {
            customer = new { name = "شهاب محمد", phone = "01146606441", email = (string?)null },
            address = new { city = City, area = (string?)null, line = "٧ شارع النيل" },
            notes = (string?)null,
            couponCode = (string?)null,
            items = new[] { new { productId = _productId, quantity = 2 } }
        });

    [Fact]
    public async Task A_placed_order_notifies_once_with_its_own_figures()
    {
        var response = await PlaceAsync();
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var database = NewContext();
        _orderId = await FindPlacedOrderAsync(response, database);

        Assert.Single(_notifier.Notices);
        var notice = _notifier.Notices[0];
        Assert.Equal(200m, notice.Total);
        Assert.Equal("EGP", notice.Currency);
        Assert.Equal(2, notice.ItemCount);
        Assert.Equal(City, notice.City);
    }

    [Fact]
    public async Task A_provider_that_is_down_does_not_cost_the_customer_the_order()
    {
        _notifier.Fail = true;

        var response = await PlaceAsync();

        // The order still exists; only the notification failed.
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var database = NewContext();
        _orderId = await FindPlacedOrderAsync(response, database);
        Assert.Equal(200m, await database.Orders.Where(order => order.Id == _orderId).Select(order => order.Total).FirstAsync());
    }

    /// <summary>
    /// The order this test just placed, found by the number the response carried. "The newest order in the
    /// table" is another class's order whenever they run together, and then this class moves or reads somebody
    /// else's row — which is how a status change came back as a conflict.
    /// </summary>
    private static async Task<Guid> FindPlacedOrderAsync(HttpResponseMessage response, Shop.Infrastructure.Persistence.ShopDbContext database)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var orderNumber = body.GetProperty("orderNumber").GetString();

        return await database.Orders.Where(order => order.OrderNumber == orderNumber).Select(order => order.Id).FirstAsync();
    }

    private sealed class RecordingNotifier : INewOrderNotifier
    {
        public List<NewOrderNotice> Notices { get; } = [];

        public bool Fail { get; set; }

        public Task NotifyAsync(NewOrderNotice notice, CancellationToken cancellationToken)
        {
            Notices.Add(notice);

            return Fail ? throw new InvalidOperationException("the provider is down") : Task.CompletedTask;
        }
    }
}
