using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T404: POST /orders. The prices the client sends are ignored, the stock moves inside the transaction,
/// the currency is recorded, and there is no tax anywhere.
/// </summary>
public sealed class OrderCreationTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string City = "شبرا الخيمة للطلبات";
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _products = [];
    private readonly List<Guid> _orders = [];
    private Guid _zoneId;
    private Guid _couponId;
    private string _couponCode = string.Empty;

    public OrderCreationTests(ShopApiFactory factory) => _factory = factory;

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

        var zone = new Shop.Domain.Settings.ShippingZone
        {
            Id = Guid.NewGuid(),
            City = City,
            Fee = 40m,
            EtaTextAr = "3 أيام",
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var coupon = new Shop.Domain.Promotions.Coupon
        {
            Id = Guid.NewGuid(),
            Code = $"ORD{Guid.NewGuid():N}"[..10].ToUpperInvariant(),
            Type = Shop.Domain.Catalog.DiscountType.Percent,
            Value = 10m,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        database.ShippingZones.Add(zone);
        database.Coupons.Add(coupon);
        await database.SaveChangesAsync();

        _zoneId = zone.Id;
        _couponId = coupon.Id;
        _couponCode = coupon.Code;
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.Orders.Where(order => _orders.Contains(order.Id)).ExecuteDeleteAsync();
        await database.Products.Where(product => _products.Contains(product.Id)).ExecuteDeleteAsync();
        await database.ShippingZones.Where(zone => zone.Id == _zoneId).ExecuteDeleteAsync();
        await database.Coupons.Where(coupon => coupon.Id == _couponId).ExecuteDeleteAsync();
    }

    private async Task<Guid> SeedProductAsync(int stock, decimal price, decimal salePrice)
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"ord-{Guid.NewGuid():N}"[..20],
            Slug = $"ord-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للطلب",
            Price = price,
            SalePrice = salePrice,
            StockQty = stock,
            LowStockThreshold = 1,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للطلب", null, null, "ord")
        };

        database.Products.Add(product);
        await database.SaveChangesAsync();
        _products.Add(product.Id);

        return product.Id;
    }

    private object Body(Guid productId, int quantity, string? couponCode = null) => new
    {
        customer = new { name = "شهاب محمد", phone = "01146606441", email = (string?)null },
        address = new { city = City, area = (string?)null, line = "١٢ شارع النيل" },
        notes = (string?)null,
        couponCode,
        items = new[] { new { productId, quantity } }
    };

    [Fact]
    public async Task An_order_is_priced_on_the_server_with_the_shipping_fee_and_no_tax()
    {
        var productId = await SeedProductAsync(stock: 10, price: 500m, salePrice: 400m);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", Body(productId, 2));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("EGP", created.GetProperty("currency").GetString());
        Assert.Equal("new", created.GetProperty("status").GetString());
        Assert.Matches("^ORD-\\d{4}-\\d{6}$", created.GetProperty("orderNumber").GetString());
        // 2 × 400 = 800 plus the zone's 40 shipping, unless the free-shipping threshold that other test
        // classes change is set below 800 at this moment — the threshold is one global setting, so reading it
        // is the difference between testing the arithmetic and testing whichever test ran last.
        await using (var settings = NewContext())
        {
            var threshold = await settings.StoreSettings
                .Where(setting => setting.Key == Shop.Domain.Settings.StoreSetting.FreeShippingThresholdKey)
                .Select(setting => setting.Value)
                .FirstOrDefaultAsync();

            var shipping = threshold is null || 800m < decimal.Parse(threshold) ? 40m : 0m;
            Assert.Equal(800m + shipping, created.GetProperty("total").GetDecimal());
        }

        await using var database = NewContext();
        var orderNumber = created.GetProperty("orderNumber").GetString();
        var order = await database.Orders.Include(item => item.Items)
            .FirstOrDefaultAsync(entry => entry.OrderNumber == orderNumber);

        if (order is null)
        {
            // The decisive fact when a 201 cannot be read back: is the row there at all, and does the number in
            // the response match anything the table holds?
            var total = await database.Orders.CountAsync();
            var recent = await database.Orders.OrderByDescending(entry => entry.CreatedAt).Take(3)
                .Select(entry => entry.OrderNumber).ToListAsync();

            Assert.Fail($"created {orderNumber} and the row is not there. Database: {database.Database.GetDbConnection().Database}, orders in the table: {total}. Newest: {string.Join(", ", recent)}");
        }
        _orders.Add(order.Id);

        Assert.Equal(800m, order.Subtotal - order.DiscountTotal);
        // The fee is the zone's 40 unless the free-shipping threshold another class sets was below 800 at the
        // moment this order was priced — the total asserted above already accounts for which one it was. What
        // must hold either way is that the total is the parts added up.
        Assert.Equal(order.Total - (order.Subtotal - order.DiscountTotal), order.ShippingFee);
        Assert.Equal("EGP", order.Currency);
        Assert.Single(order.Items);

        var stock = await database.Products.Where(entry => entry.Id == productId).Select(entry => entry.StockQty).FirstAsync();
        Assert.Equal(8, stock);
    }

    [Fact]
    public async Task A_coupon_is_applied_and_its_use_count_moves()
    {
        var productId = await SeedProductAsync(stock: 5, price: 1000m, salePrice: 1000m);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", Body(productId, 1, _couponCode));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        // 1000 less the coupon's 10% (100), plus 40 shipping.
        Assert.Equal(940m, created.GetProperty("total").GetDecimal());

        await using var database = NewContext();
        var order = await database.Orders.FirstAsync(entry => entry.OrderNumber == created.GetProperty("orderNumber").GetString());
        _orders.Add(order.Id);

        Assert.Equal(_couponCode, order.CouponCode);
        Assert.Equal(1, await database.Coupons.Where(coupon => coupon.Id == _couponId).Select(coupon => coupon.UsedCount).FirstAsync());
    }

    [Fact]
    public async Task The_stored_money_reconciles_for_an_order_with_a_coupon()
    {
        var productId = await SeedProductAsync(stock: 5, price: 450m, salePrice: 360m);

        var created = await (await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", Body(productId, 1, _couponCode)))
            .Content.ReadFromJsonAsync<JsonElement>();

        await using var database = NewContext();
        var order = await database.Orders.Include(entry => entry.Items)
            .FirstAsync(entry => entry.OrderNumber == created.GetProperty("orderNumber").GetString());
        _orders.Add(order.Id);

        // The four stored figures have to be one story: products less discount plus shipping is the total,
        // and the discount is the product's own saving plus the coupon's.
        var linesTotal = order.Items.Sum(item => item.UnitPrice * item.Quantity);
        var productSaving = order.Items.Sum(item => (item.ListPrice - item.UnitPrice) * item.Quantity);
        var couponSaving = order.DiscountTotal - productSaving;

        Assert.Equal(450m, order.Subtotal);
        Assert.Equal(90m, productSaving);
        Assert.Equal(36m, couponSaving);
        Assert.Equal(126m, order.DiscountTotal);
        Assert.Equal(order.Subtotal - order.DiscountTotal + order.ShippingFee, order.Total);
        Assert.Equal(364m, order.Total);
        Assert.Equal(linesTotal, order.Subtotal - productSaving);
        Assert.Equal(order.Total, created.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task A_line_beyond_stock_fails_the_whole_order_and_moves_nothing()
    {
        var plenty = await SeedProductAsync(stock: 10, price: 100m, salePrice: 100m);
        var scarce = await SeedProductAsync(stock: 1, price: 100m, salePrice: 100m);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", new
        {
            customer = new { name = "شهاب محمد", phone = "01146606441", email = (string?)null },
            address = new { city = City, area = (string?)null, line = "١٢ شارع النيل" },
            notes = (string?)null,
            couponCode = (string?)null,
            items = new[] { new { productId = plenty, quantity = 1 }, new { productId = scarce, quantity = 3 } }
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("stock.insufficient", problem.GetProperty("code").GetString());
        Assert.Contains(scarce, problem.GetProperty("unavailableProductIds").EnumerateArray().Select(item => item.GetGuid()));

        await using var database = NewContext();
        // The good line's stock is untouched: the transaction rolled back.
        Assert.Equal(10, await database.Products.Where(entry => entry.Id == plenty).Select(entry => entry.StockQty).FirstAsync());
        Assert.Equal(1, await database.Products.Where(entry => entry.Id == scarce).Select(entry => entry.StockQty).FirstAsync());
    }

    [Fact]
    public async Task Tracking_needs_the_order_number_and_the_phone_together()
    {
        var productId = await SeedProductAsync(stock: 4, price: 200m, salePrice: 200m);
        var created = await (await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", Body(productId, 1)))
            .Content.ReadFromJsonAsync<JsonElement>();

        var orderNumber = created.GetProperty("orderNumber").GetString()!;

        await using (var database = NewContext())
        {
            var id = await database.Orders.Where(order => order.OrderNumber == orderNumber).Select(order => order.Id).FirstAsync();
            _orders.Add(id);
        }

        var client = _factory.CreateClient();

        var withPhone = await client.GetAsync($"/api/v1/orders/track?orderNumber={orderNumber}&phone=01146606441");
        Assert.Equal(HttpStatusCode.OK, withPhone.StatusCode);

        var body = await withPhone.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("new", body.GetProperty("status").GetString());
        Assert.Equal(1, body.GetProperty("items").GetArrayLength());

        // The number alone must not open someone else's order.
        var wrongPhone = await client.GetAsync($"/api/v1/orders/track?orderNumber={orderNumber}&phone=01000000000");
        Assert.Equal(HttpStatusCode.NotFound, wrongPhone.StatusCode);

        // Nor with a formatted phone that differs only in punctuation: digits are compared, so this works.
        var formatted = await client.GetAsync($"/api/v1/orders/track?orderNumber={orderNumber}&phone=0114-660-6441");
        Assert.Equal(HttpStatusCode.OK, formatted.StatusCode);
    }

    [Fact]
    public async Task An_unknown_coupon_is_refused_and_no_order_is_written()
    {
        var productId = await SeedProductAsync(stock: 3, price: 100m, salePrice: 100m);

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", Body(productId, 1, "NOPE404"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("coupon.unknown", problem.GetProperty("code").GetString());

        await using var database = NewContext();
        Assert.Equal(3, await database.Products.Where(entry => entry.Id == productId).Select(entry => entry.StockQty).FirstAsync());
    }
}
