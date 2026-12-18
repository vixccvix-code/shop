using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T502: the dashboard's six reads. The two that can be wrong in a way nobody notices are revenue — a
/// cancelled order never earned anything — and the sales series, where a quiet day must be a zero rather than
/// a gap.
/// </summary>
public sealed class DashboardTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string Marker = "dashboard-test";
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _orders = [];

    public DashboardTests(ShopApiFactory factory) => _factory = factory;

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
    }

    private async Task<Guid> SeedOrderAsync(decimal total, Shop.Domain.Orders.OrderStatus status, DateTimeOffset createdAt)
    {
        await using var database = NewContext();
        var order = new Shop.Domain.Orders.Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = $"ORD-T-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            Status = status,
            Currency = "EGP",
            CustomerName = Marker,
            CustomerPhone = "01100000077",
            City = "القاهرة",
            AddressLine = "شارع",
            PaymentMethod = "cod",
            Subtotal = total,
            DiscountTotal = 0m,
            ShippingFee = 0m,
            Total = total,
            CreatedAt = createdAt.ToUniversalTime(),
            UpdatedAt = createdAt.ToUniversalTime()
        };

        database.Orders.Add(order);
        await database.SaveChangesAsync();
        _orders.Add(order.Id);

        return order.Id;
    }

    [Fact]
    public async Task Revenue_counts_orders_that_earned_and_never_a_cancelled_one()
    {
        var today = DateTimeOffset.Now;
        var startOfDay = new DateTimeOffset(today.Year, today.Month, today.Day, 0, 5, 0, today.Offset);

        await SeedOrderAsync(500m, Shop.Domain.Orders.OrderStatus.Delivered, startOfDay);
        await SeedOrderAsync(300m, Shop.Domain.Orders.OrderStatus.New, startOfDay);
        // A cancelled order never earned anything, and counting it would flatter the day.
        await SeedOrderAsync(999m, Shop.Domain.Orders.OrderStatus.Cancelled, startOfDay);

        var client = await AdminApiClient.CreateAsync(_factory);
        var summary = await (await client.GetAsync("/api/v1/admin/dashboard/summary")).Content.ReadFromJsonAsync<JsonElement>();

        // The day's figures include the shop's other orders, so this asserts the cancelled 999 is excluded by
        // comparing against a second read after cancelling one of the earning orders.
        var before = summary.GetProperty("todayRevenue").GetDecimal();

        await using var database = NewContext();
        var earning = _orders.First();
        await database.Orders.Where(order => order.Id == earning)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, Shop.Domain.Orders.OrderStatus.Cancelled));

        var after = await (await client.GetAsync("/api/v1/admin/dashboard/summary")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(before > after.GetProperty("todayRevenue").GetDecimal(), "cancelling an earning order must lower the day's revenue");
    }

    [Fact]
    public async Task The_sales_series_covers_every_day_in_the_range_including_the_quiet_ones()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var series = await (await client.GetAsync("/api/v1/admin/dashboard/sales?range=7d")).Content.ReadFromJsonAsync<JsonElement>();

        var points = series.EnumerateArray().ToList();

        Assert.Equal(7, points.Count);
        Assert.All(points, point => Assert.False(string.IsNullOrWhiteSpace(point.GetProperty("label").GetString())));
        Assert.Contains(points, point => point.GetProperty("value").GetDecimal() == 0m);
    }

    [Fact]
    public async Task The_status_distribution_adds_up_to_the_orders_that_exist()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // Read the total on both sides of the dashboard call. Other test classes place orders while this runs,
        // so the honest assertion is that the slices add up to a number that existed at some point between the
        // two reads — a slice missing entirely still falls below the first total and is caught.
        int Total()
        {
            using var database = NewContext();

            return database.Orders.Count();
        }

        var before = Total();
        var slices = await (await client.GetAsync("/api/v1/admin/dashboard/order-status")).Content.ReadFromJsonAsync<JsonElement>();
        var after = Total();

        var sum = slices.EnumerateArray().Sum(slice => slice.GetProperty("count").GetInt32());
        var statuses = slices.EnumerateArray().Select(slice => slice.GetProperty("status").GetString()).ToList();

        Assert.InRange(sum, before, after);
        Assert.Equal(statuses.Count, statuses.Distinct().Count());
    }

    [Fact]
    public async Task The_dashboard_reads_need_a_session()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/dashboard/summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/dashboard/insights")).StatusCode);
    }

    [Fact]
    public async Task The_insights_always_say_something()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var insights = await (await client.GetAsync("/api/v1/admin/dashboard/insights")).Content.ReadFromJsonAsync<JsonElement>();

        var items = insights.EnumerateArray().ToList();

        Assert.NotEmpty(items);
        Assert.All(items, insight => Assert.False(string.IsNullOrWhiteSpace(insight.GetProperty("title").GetString())));
        Assert.All(items, insight => Assert.Contains(insight.GetProperty("tone").GetString(), new[] { "default", "success", "warning", "danger" }));
    }
}
