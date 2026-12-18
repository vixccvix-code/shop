using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T406: the admin moves an order, and the two consequences the spec is explicit about follow — a cancel
/// puts the stock back (BR-2), a delivery raises sales_count and a return lowers it (BR-4).
/// </summary>
public sealed class AdminOrderStatusTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string City = "مدينة نصر للطلبات";
    private readonly ShopApiFactory _factory;
    private Guid _productId;
    private Guid _zoneId;
    private Guid _orderId;
    private string _orderNumber = string.Empty;

    public AdminOrderStatusTests(ShopApiFactory factory) => _factory = factory;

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
            Sku = $"adm-{Guid.NewGuid():N}"[..20],
            Slug = $"adm-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للإدارة",
            Price = 100m,
            SalePrice = 100m,
            StockQty = 10,
            LowStockThreshold = 1,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للإدارة", null, null, "adm")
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

        // The order is placed through the public endpoint, so the test moves a real order rather than a
        // fixture that might not match what the shop writes.
        var orderResponse = await _factory.CreateClient().PostAsJsonAsync("/api/v1/orders", new
        {
            customer = new { name = "شهاب محمد", phone = "01146606441", email = (string?)null },
            address = new { city = City, area = (string?)null, line = "٥ شارع الجمهورية" },
            notes = (string?)null,
            couponCode = (string?)null,
            items = new[] { new { productId = _productId, quantity = 3 } }
        });

        // Named rather than assumed: when this setup fails, the next assertion used to read a body that was not
        // an order and throw something that said nothing about why.
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);

        var created = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        _orderNumber = created.GetProperty("orderNumber").GetString()!;

        await using var after = NewContext();
        _orderId = await after.Orders.Where(order => order.OrderNumber == _orderNumber).Select(order => order.Id).FirstAsync();
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.Orders.Where(order => order.Id == _orderId).ExecuteDeleteAsync();
        await database.Products.Where(product => product.Id == _productId).ExecuteDeleteAsync();
        await database.ShippingZones.Where(zone => zone.Id == _zoneId).ExecuteDeleteAsync();
    }

    private async Task<int> StockAsync()
    {
        await using var database = NewContext();

        return await database.Products.Where(product => product.Id == _productId).Select(product => product.StockQty).FirstAsync();
    }

    private async Task<int> SalesAsync()
    {
        await using var database = NewContext();

        return await database.Products.Where(product => product.Id == _productId).Select(product => product.SalesCount).FirstAsync();
    }

    [Fact]
    public async Task The_admin_list_and_detail_show_the_order()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var list = await (await client.GetAsync($"/api/v1/admin/orders?q={_orderNumber}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(_orderNumber, list.EnumerateArray().Select(item => item.GetProperty("orderNumber").GetString()));

        // The status code first: a problem response carries a numeric `status`, and reading that as a string
        // threw an exception that hid which response had come back.
        var detailResponse = await client.GetAsync($"/api/v1/admin/orders/{_orderId}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);

        var detail = await detailResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("new", detail.GetProperty("status").GetString());
        Assert.Equal(1, detail.GetProperty("items").GetArrayLength());
        Assert.Equal(1, detail.GetProperty("history").GetArrayLength());
    }

    [Fact]
    public async Task The_admin_detail_figures_reconcile_with_each_other()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var detail = await (await client.GetAsync($"/api/v1/admin/orders/{_orderId}")).Content.ReadFromJsonAsync<JsonElement>();

        var subtotal = detail.GetProperty("subtotal").GetDecimal();
        var discount = detail.GetProperty("discountTotal").GetDecimal();
        var shipping = detail.GetProperty("shippingFee").GetDecimal();
        var total = detail.GetProperty("total").GetDecimal();

        // What the screen shows has to be arithmetic a person can follow: products less discount plus
        // shipping is the total, and the lines add up to products less the product's own discount.
        Assert.Equal(subtotal - discount + shipping, total);

        var items = detail.GetProperty("items").EnumerateArray().ToList();
        var lineSum = items.Sum(item => item.GetProperty("lineTotal").GetDecimal());
        var listSum = items.Sum(item => item.GetProperty("listPrice").GetDecimal() * item.GetProperty("quantity").GetInt32());

        Assert.Equal(listSum, subtotal);
        Assert.Equal(subtotal - discount, lineSum);
    }

    [Fact]
    public async Task A_cancel_puts_the_stock_back_and_confirm_does_not()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // 10 - 3 at creation.
        Assert.Equal(7, await StockAsync());

        await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status = "confirmed", note = (string?)null });
        Assert.Equal(7, await StockAsync());

        var cancelled = await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status = "cancelled", note = "العميل غيّر رأيه" });
        Assert.Equal(HttpStatusCode.OK, cancelled.StatusCode);
        Assert.Equal(10, await StockAsync());
    }

    [Fact]
    public async Task A_delivery_raises_sales_count_and_a_return_lowers_it()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        foreach (var status in new[] { "confirmed", "processing", "out_for_delivery", "delivered" })
        {
            var moved = await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status, note = (string?)null });
            Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        }

        Assert.Equal(1, await SalesAsync());

        await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status = "returned", note = (string?)null });
        Assert.Equal(0, await SalesAsync());
    }

    [Fact]
    public async Task An_order_moves_through_every_allowed_transition_in_one_sequence()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var moves = new[] { "confirmed", "processing", "out_for_delivery", "delivered", "returned" };

        foreach (var status in moves)
        {
            var moved = await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status, note = (string?)null });
            Assert.Equal(HttpStatusCode.OK, moved.StatusCode);

            var body = await moved.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(status, body.GetProperty("status").GetString());
        }

        // Every move has to leave a row of its own: one created row plus one per transition, each carrying
        // the state it came from. This is the shape that failed — the second move tried to UPDATE the first
        // move's row instead of inserting a new one — so the count and the chain are both asserted.
        var detail = await (await client.GetAsync($"/api/v1/admin/orders/{_orderId}")).Content.ReadFromJsonAsync<JsonElement>();
        var history = detail.GetProperty("history").EnumerateArray().ToList();

        Assert.Equal(moves.Length + 1, history.Count);
        Assert.Null(history[0].GetProperty("fromStatus").GetString());

        // history[0] is the creation (no from-state); each later row's from-state is the row before it.
        for (var index = 1; index < history.Count; index++)
        {
            Assert.Equal(index == 1 ? "new" : moves[index - 2], history[index].GetProperty("fromStatus").GetString());
            Assert.Equal(moves[index - 1], history[index].GetProperty("toStatus").GetString());
        }
    }

    [Fact]
    public async Task Delivering_twice_does_not_double_the_sales_count()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        foreach (var status in new[] { "confirmed", "processing", "out_for_delivery", "delivered" })
        {
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status, note = (string?)null })).StatusCode);
        }

        Assert.Equal(1, await SalesAsync());

        // The second delivered is refused by the transition table, and the counter stays where the first
        // delivery put it — which is the point of the test: the table is what is in force, not the caller.
        var second = await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status = "delivered", note = (string?)null });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(1, await SalesAsync());
    }

    [Fact]
    public async Task A_forbidden_move_is_refused_and_changes_nothing()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // new → delivered skips the states in between.
        var refused = await client.PostAsJsonAsync($"/api/v1/admin/orders/{_orderId}/status", new { status = "delivered", note = (string?)null });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);

        var problem = await refused.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("order.status_transition", problem.GetProperty("code").GetString());

        // The status code first: a problem response carries a numeric `status`, and reading that as a string
        // threw an exception that hid which response had come back.
        var detailResponse = await client.GetAsync($"/api/v1/admin/orders/{_orderId}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);

        var detail = await detailResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("new", detail.GetProperty("status").GetString());
        Assert.Equal(7, await StockAsync());
    }
}
