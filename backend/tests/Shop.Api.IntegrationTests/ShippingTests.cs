using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T402: shipping zones carry a fee and a duration, and the free-shipping threshold comes from
/// store_settings alone — which one test here checks by reading the table directly.
/// </summary>
public sealed class ShippingTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private const string City = "شبرا الخيمة";
    private readonly ShopApiFactory _factory;
    private Guid _zoneId;

    public ShippingTests(ShopApiFactory factory) => _factory = factory;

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
        var zone = new Shop.Domain.Settings.ShippingZone
        {
            Id = Guid.NewGuid(),
            City = City,
            Area = "المنطقة الأولى",
            Fee = 45m,
            EtaTextAr = "2 إلى 4 أيام عمل",
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        database.ShippingZones.Add(zone);
        await database.SaveChangesAsync();
        _zoneId = zone.Id;
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.ShippingZones.Where(zone => zone.Id == _zoneId).ExecuteDeleteAsync();
        await database.StoreSettings
            .Where(setting => setting.Key == Shop.Domain.Settings.StoreSetting.FreeShippingThresholdKey)
            .ExecuteDeleteAsync();
    }

    private async Task SetThresholdAsync(decimal? value)
    {
        await using var database = NewContext();
        var key = Shop.Domain.Settings.StoreSetting.FreeShippingThresholdKey;
        await database.StoreSettings.Where(setting => setting.Key == key).ExecuteDeleteAsync();

        if (value is not null)
        {
            database.StoreSettings.Add(new Shop.Domain.Settings.StoreSetting
            {
                Key = key,
                Value = value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        await database.SaveChangesAsync();
    }

    [Fact]
    public async Task A_quote_charges_the_zones_fee_and_carries_its_duration()
    {
        await SetThresholdAsync(null);

        var body = await (await _factory.CreateClient().GetAsync($"/api/v1/shipping/quote?city={Uri.EscapeDataString(City)}&area={Uri.EscapeDataString("المنطقة الأولى")}&subtotal=200"))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(45m, body.GetProperty("fee").GetDecimal());
        Assert.False(body.GetProperty("freeShippingApplied").GetBoolean());
        Assert.Equal("2 إلى 4 أيام عمل", body.GetProperty("etaTextAr").GetString());
    }

    [Fact]
    public async Task A_subtotal_at_or_above_the_threshold_makes_the_fee_zero()
    {
        await SetThresholdAsync(500m);

        var atThreshold = await (await _factory.CreateClient().GetAsync($"/api/v1/shipping/quote?city={Uri.EscapeDataString(City)}&subtotal=500"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var below = await (await _factory.CreateClient().GetAsync($"/api/v1/shipping/quote?city={Uri.EscapeDataString(City)}&subtotal=499.99"))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(0m, atThreshold.GetProperty("fee").GetDecimal());
        Assert.True(atThreshold.GetProperty("freeShippingApplied").GetBoolean());
        Assert.Equal(45m, below.GetProperty("fee").GetDecimal());
    }

    [Fact]
    public async Task With_no_threshold_row_there_is_no_free_shipping()
    {
        await SetThresholdAsync(null);

        var body = await (await _factory.CreateClient().GetAsync($"/api/v1/shipping/quote?city={Uri.EscapeDataString(City)}&subtotal=100000"))
            .Content.ReadFromJsonAsync<JsonElement>();

        // BR-3: an absent threshold means no free shipping, not free shipping at zero.
        Assert.Equal(45m, body.GetProperty("fee").GetDecimal());
        Assert.False(body.GetProperty("freeShippingApplied").GetBoolean());
    }

    [Fact]
    public async Task The_threshold_lives_in_store_settings_and_the_zone_has_no_such_column()
    {
        await SetThresholdAsync(750m);

        await using var database = NewContext();
        var stored = await database.StoreSettings
            .Where(setting => setting.Key == Shop.Domain.Settings.StoreSetting.FreeShippingThresholdKey)
            .Select(setting => setting.Value)
            .FirstAsync();

        Assert.Equal("750", stored);

        // The zones table has no column that could hold a threshold, which is what makes BR-3 structural.
        var zoneColumns = await database.Database
            .SqlQuery<string>($"select column_name as \"Value\" from information_schema.columns where table_name = 'shipping_zones'")
            .ToListAsync();

        Assert.DoesNotContain(zoneColumns, name => name.Contains("free", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(zoneColumns, name => name.Contains("threshold", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task The_admin_crud_needs_its_permission_and_writes_a_zone()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/shipping-zones")).StatusCode);

        var client = await AdminApiClient.CreateAsync(_factory);
        var created = await client.PostAsJsonAsync("/api/v1/admin/shipping-zones", new
        {
            city = "طنطا",
            area = (string?)null,
            fee = 30m,
            etaTextAr = "3 أيام",
            etaTextEn = (string?)null,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var zone = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = zone.GetProperty("id").GetGuid();

        try
        {
            var zones = await (await client.GetAsync("/api/v1/admin/shipping-zones")).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Contains(id, zones.EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/admin/shipping-zones/{id}");
        }
    }
}
