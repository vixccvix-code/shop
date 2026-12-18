using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>T403: a coupon validates against its own limits, and the admin can create one.</summary>
public sealed class CouponTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _created = [];
    private readonly string _code = $"T{Guid.NewGuid():N}"[..8].ToUpperInvariant();

    public CouponTests(ShopApiFactory factory) => _factory = factory;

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
        await database.Coupons.Where(coupon => _created.Contains(coupon.Id)).ExecuteDeleteAsync();
    }

    private async Task<Guid> SeedAsync(Action<Shop.Domain.Promotions.Coupon>? configure = null)
    {
        await using var database = NewContext();
        var coupon = new Shop.Domain.Promotions.Coupon
        {
            Id = Guid.NewGuid(),
            Code = _code,
            Type = Shop.Domain.Catalog.DiscountType.Percent,
            Value = 10m,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        configure?.Invoke(coupon);
        database.Coupons.Add(coupon);
        await database.SaveChangesAsync();
        _created.Add(coupon.Id);

        return coupon.Id;
    }

    private async Task<JsonElement> ValidateAsync(decimal subtotal, string? code = null)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/coupons/validate", new { code = code ?? _code, subtotal });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task A_percent_coupon_takes_its_percentage()
    {
        await SeedAsync();

        var body = await ValidateAsync(1000m);

        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.Equal(100m, body.GetProperty("discount").GetDecimal());
    }

    [Fact]
    public async Task A_coupon_below_its_minimum_subtotal_is_refused_with_its_code()
    {
        await SeedAsync(coupon => coupon.MinSubtotal = 500m);

        var body = await ValidateAsync(400m);

        Assert.False(body.GetProperty("valid").GetBoolean());
        Assert.Equal("coupon.min_subtotal", body.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task A_capped_percentage_never_exceeds_its_cap()
    {
        await SeedAsync(coupon => coupon.MaxDiscount = 75m);

        var body = await ValidateAsync(5000m);

        Assert.Equal(75m, body.GetProperty("discount").GetDecimal());
    }

    [Fact]
    public async Task An_expired_or_exhausted_coupon_is_refused()
    {
        await SeedAsync(coupon => coupon.EndsAt = DateTimeOffset.UtcNow.AddDays(-1));
        var expired = await ValidateAsync(1000m);
        Assert.Equal("coupon.expired", expired.GetProperty("errorCode").GetString());

        await using var database = NewContext();
        await database.Coupons.Where(coupon => _created.Contains(coupon.Id)).ExecuteUpdateAsync(setters => setters
            .SetProperty(coupon => coupon.EndsAt, (DateTimeOffset?)null)
            .SetProperty(coupon => coupon.MaxUses, 2)
            .SetProperty(coupon => coupon.UsedCount, 2));

        var exhausted = await ValidateAsync(1000m);
        Assert.Equal("coupon.exhausted", exhausted.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task An_unknown_code_is_refused_without_revealing_anything()
    {
        var body = await ValidateAsync(1000m, $"NOPE{Guid.NewGuid():N}"[..10]);

        Assert.False(body.GetProperty("valid").GetBoolean());
        Assert.Equal("coupon.unknown", body.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task The_admin_can_create_a_coupon_and_the_validation_then_uses_it()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var code = $"A{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var created = await client.PostAsJsonAsync("/api/v1/admin/coupons", new
        {
            code,
            type = "fixed",
            value = 50m,
            minSubtotal = (decimal?)null,
            maxDiscount = (decimal?)null,
            maxUses = (int?)null,
            startsAt = (DateTimeOffset?)null,
            endsAt = (DateTimeOffset?)null,
            isActive = true
        });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        _created.Add(id);

        var body = await ValidateAsync(300m, code);
        Assert.True(body.GetProperty("valid").GetBoolean());
        Assert.Equal(50m, body.GetProperty("discount").GetDecimal());
    }
}
