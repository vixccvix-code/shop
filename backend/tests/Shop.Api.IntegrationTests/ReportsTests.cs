using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T503: the three reports and their exports. The reports reuse the dashboard's definition of revenue, so
/// these tests check the arithmetic rather than the wording: a cancelled order earns nothing and a product's
/// stock value is what is left times its sale price.
/// </summary>
public sealed class ReportsTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _orders = [];
    private readonly List<Guid> _products = [];

    public ReportsTests(ShopApiFactory factory) => _factory = factory;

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
        await database.Orders.Where(order => _orders.Contains(order.Id)).ExecuteDeleteAsync();
        await database.Products.Where(product => _products.Contains(product.Id)).ExecuteDeleteAsync();
    }

    private string _sku = string.Empty;

    private async Task<Guid> SeedProductAsync(int stock, decimal salePrice)
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"rep-{Guid.NewGuid():N}"[..20],
            Slug = $"rep-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للتقرير",
            Price = salePrice,
            SalePrice = salePrice,
            StockQty = stock,
            LowStockThreshold = 2,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للتقرير", null, null, "rep")
        };

        database.Products.Add(product);
        await database.SaveChangesAsync();
        _products.Add(product.Id);
        _sku = product.Sku;

        return product.Id;
    }

    private async Task<Guid> SeedOrderAsync(Guid productId, int quantity, decimal lineTotal, Shop.Domain.Orders.OrderStatus status, DateTimeOffset? at = null)
    {
        await using var database = NewContext();
        var now = (at ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var order = new Shop.Domain.Orders.Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-R-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            Status = status,
            Currency = "EGP",
            CustomerName = "عميل التقرير",
            CustomerPhone = "01100000088",
            City = "القاهرة",
            AddressLine = "شارع",
            PaymentMethod = "cod",
            Subtotal = lineTotal,
            DiscountTotal = 0m,
            ShippingFee = 0m,
            Total = lineTotal,
            CreatedAt = now,
            UpdatedAt = now
        };

        order.Items.Add(new Shop.Domain.Orders.OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            ProductId = productId,
            Sku = _sku,
            NameAr = "منتج للتقرير",
            UnitPrice = lineTotal / quantity,
            ListPrice = lineTotal / quantity,
            Quantity = quantity,
            LineTotal = lineTotal
        });

        database.Orders.Add(order);
        await database.SaveChangesAsync();
        _orders.Add(order.Id);

        return order.Id;
    }

    [Fact]
    public async Task The_sales_report_sums_the_days_and_ignores_a_cancelled_order()
    {
        // A window of its own, forty days back, so no other test's order can land inside it while this runs.
        var day = DateTimeOffset.UtcNow.AddDays(-40);
        var productId = await SeedProductAsync(stock: 10, salePrice: 100m);

        await SeedOrderAsync(productId, quantity: 2, lineTotal: 200m, Shop.Domain.Orders.OrderStatus.Delivered, day);
        await SeedOrderAsync(productId, quantity: 3, lineTotal: 300m, Shop.Domain.Orders.OrderStatus.Cancelled, day);

        var client = await AdminApiClient.CreateAsync(_factory);
        var from = Uri.EscapeDataString(day.AddHours(-1).ToString("o"));
        var to = Uri.EscapeDataString(day.AddHours(1).ToString("o"));
        var rows = await (await client.GetAsync($"/api/v1/admin/reports/sales?from={from}&to={to}")).Content.ReadFromJsonAsync<JsonElement>();

        var total = rows.EnumerateArray().Sum(row => row.GetProperty("revenue").GetDecimal());
        var orders = rows.EnumerateArray().Sum(row => row.GetProperty("orders").GetInt32());

        // The cancelled 300 is not in the revenue: only what earned is counted.
        Assert.Equal(200m, total);
        Assert.Equal(1, orders);
    }

    [Fact]
    public async Task The_products_report_carries_what_sold_and_what_is_left()
    {
        var productId = await SeedProductAsync(stock: 7, salePrice: 100m);
        await SeedOrderAsync(productId, quantity: 3, lineTotal: 300m, Shop.Domain.Orders.OrderStatus.Delivered);

        var client = await AdminApiClient.CreateAsync(_factory);
        var rows = await (await client.GetAsync("/api/v1/admin/reports/products")).Content.ReadFromJsonAsync<JsonElement>();

        var mine = rows.EnumerateArray().Where(row => row.GetProperty("sku").GetString() == _sku).ToList();

        Assert.Single(mine);
        Assert.Equal(3, mine[0].GetProperty("sold").GetInt32());
        Assert.Equal(7, mine[0].GetProperty("stockQty").GetInt32());
    }

    [Fact]
    public async Task The_inventory_report_values_the_stock_at_its_sale_price()
    {
        await SeedProductAsync(stock: 4, salePrice: 250m);

        var client = await AdminApiClient.CreateAsync(_factory);
        var rows = await (await client.GetAsync("/api/v1/admin/reports/inventory")).Content.ReadFromJsonAsync<JsonElement>();

        var mine = rows.EnumerateArray().Where(row => row.GetProperty("sku").GetString() == _sku).ToList();

        Assert.Single(mine);
        Assert.Equal(4, mine[0].GetProperty("stockQty").GetInt32());
        Assert.Equal(1000m, mine[0].GetProperty("stockValue").GetDecimal());
    }

    [Fact]
    public async Task Each_report_exports_a_workbook_and_an_unknown_one_is_refused()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        foreach (var kind in new[] { "sales", "products", "inventory" })
        {
            var response = await client.GetAsync($"/api/v1/admin/reports/{kind}/export");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType?.MediaType);
            Assert.True((await response.Content.ReadAsByteArrayAsync()).Length > 0);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/v1/admin/reports/nonsense/export")).StatusCode);
    }

    [Fact]
    public async Task The_reports_need_a_session()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/reports/sales")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/reports/inventory/export")).StatusCode);
    }
}
