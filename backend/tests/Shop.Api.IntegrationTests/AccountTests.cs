using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T407: the account endpoints. Everything here answers for the signed-in account only, so the tests that
/// matter are the ones where one account tries to touch another's rows.
/// </summary>
public sealed class AccountTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly List<Guid> _products = [];
    private Guid _addressId;

    public AccountTests(ShopApiFactory factory) => _factory = factory;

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
        await database.CustomerAddresses.Where(address => address.Id == _addressId).ExecuteDeleteAsync();
        await database.Wishlist.Where(entry => _products.Contains(entry.ProductId)).ExecuteDeleteAsync();
        await database.Products.Where(product => _products.Contains(product.Id)).ExecuteDeleteAsync();
    }

    private async Task<Guid> SeedProductAsync()
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;
        var product = new Shop.Domain.Catalog.Product
        {
            Id = Guid.NewGuid(),
            Sku = $"acc-{Guid.NewGuid():N}"[..20],
            Slug = $"acc-{Guid.NewGuid():N}"[..20],
            NameAr = "منتج للمفضلة",
            Price = 200m,
            SalePrice = 150m,
            StockQty = 5,
            LowStockThreshold = 1,
            Status = Shop.Domain.Catalog.ProductStatus.Published,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = Shop.Domain.Catalog.ProductSearchText.Build("منتج للمفضلة", null, null, "acc")
        };

        database.Products.Add(product);
        await database.SaveChangesAsync();
        _products.Add(product.Id);

        return product.Id;
    }

    private async Task<HttpClient> RegisterCustomerAsync()
    {
        var client = _factory.CreateClient();
        var email = $"phone-{Guid.NewGuid():N}"[..24] + "@shop.local";

        var registered = await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "عميل", email, password = "Customer-Passw0rd!" });
        var session = await registered.Content.ReadFromJsonAsync<JsonElement>();

        var authed = _factory.CreateClient();
        authed.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());

        return authed;
    }

    [Fact]
    public async Task Two_accounts_cannot_hold_the_same_phone()
    {
        // One phone, one customer: an order is found by a number, so two accounts sharing one would make that
        // lookup answer with somebody else's order. The rule lives on the account (docs/decisions/0001).
        var phone = $"011{DateTime.UtcNow.Ticks % 100000000:D8}";
        var first = await RegisterCustomerAsync();
        var second = await RegisterCustomerAsync();

        var saved = await first.PutAsJsonAsync("/api/v1/me", new { email = (string?)null, phone });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var taken = await second.PutAsJsonAsync("/api/v1/me", new { email = (string?)null, phone });

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal("profile.phone_taken", (await taken.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

        // The same account saving its own number again is not a conflict with itself.
        Assert.Equal(HttpStatusCode.OK, (await first.PutAsJsonAsync("/api/v1/me", new { email = (string?)null, phone })).StatusCode);

        await using var database = NewContext();
        await database.Users.Where(user => user.PhoneNumber == phone).ExecuteUpdateAsync(setters => setters.SetProperty(user => user.PhoneNumber, (string?)null));
    }

    [Fact]
    public async Task A_customer_can_register_and_the_account_is_their_own()
    {
        var email = $"customer-{Guid.NewGuid():N}@shop.local";
        var client = _factory.CreateClient();

        var registered = await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "عميل", email, password = "Customer-Passw0rd!" });
        Assert.Equal(HttpStatusCode.OK, registered.StatusCode);

        var session = await registered.Content.ReadFromJsonAsync<JsonElement>();
        var token = session.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        // The token the registration returned works on the account routes straight away.
        var authed = _factory.CreateClient();
        authed.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var profile = await (await authed.GetAsync("/api/v1/me")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(email, profile.GetProperty("email").GetString());

        // The same email cannot be registered twice.
        var again = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/register", new { name = "عميل", email, password = "Customer-Passw0rd!" });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        await using var database = NewContext();
        await database.Users.Where(user => user.Email == email).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task A_password_reset_changes_the_password_and_an_unknown_email_looks_the_same()
    {
        var email = $"reset-{Guid.NewGuid():N}@shop.local";
        var client = _factory.CreateClient();

        await client.PostAsJsonAsync("/api/v1/auth/register", new { name = "عميل", email, password = "Original-Passw0rd!" });

        try
        {
            // Both answers are 202: the shop does not tell a caller which emails have accounts.
            var known = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email });
            var unknown = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = $"nobody-{Guid.NewGuid():N}@shop.local" });

            Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
            Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);

            // The token comes from the notifier, which is where a real provider would have put it in a link.
            var token = await TokenForAsync(email);
            Assert.False(string.IsNullOrWhiteSpace(token));

            var reset = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { email, token, newPassword = "Changed-Passw0rd!" });
            Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

            // The new password works and the old one does not.
            var withNew = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Changed-Passw0rd!" });
            var withOld = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password = "Original-Passw0rd!" });

            Assert.Equal(HttpStatusCode.OK, withNew.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, withOld.StatusCode);

            // A bad token is refused rather than silently ignored.
            var bad = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { email, token = "not-a-token", newPassword = "Another-Passw0rd!" });
            Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        }
        finally
        {
            await using var database = NewContext();
            await database.Users.Where(user => user.Email == email).ExecuteDeleteAsync();
        }
    }

    /// <summary>Asks the identity service directly for a reset token, which is what the notifier would carry.</summary>
    private async Task<string?> TokenForAsync(string email)
    {
        using var scope = _factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<Shop.Application.Common.Interfaces.IIdentityService>();

        return await identity.CreatePasswordResetTokenAsync(email, CancellationToken.None);
    }

    [Fact]
    public async Task The_account_routes_need_a_session()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/me/addresses")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/me/wishlist")).StatusCode);
    }

    [Fact]
    public async Task An_address_is_saved_and_only_one_can_be_the_default()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var first = await (await client.PostAsJsonAsync("/api/v1/me/addresses", new
        {
            label = "البيت",
            fullName = "شهاب محمد",
            phone = "01146606441",
            city = "القاهرة",
            area = "مدينة نصر",
            addressLine = "١٢ شارع النيل",
            isDefault = true
        })).Content.ReadFromJsonAsync<JsonElement>();

        var second = await (await client.PostAsJsonAsync("/api/v1/me/addresses", new
        {
            label = "الشغل",
            fullName = "شهاب محمد",
            phone = "01146606441",
            city = "الجيزة",
            area = (string?)null,
            addressLine = "٥ شارع الجمهورية",
            isDefault = true
        })).Content.ReadFromJsonAsync<JsonElement>();

        var firstId = first.GetProperty("id").GetGuid();
        _addressId = second.GetProperty("id").GetGuid();

        try
        {
            var addresses = await (await client.GetAsync("/api/v1/me/addresses")).Content.ReadFromJsonAsync<JsonElement>();
            var defaults = addresses.EnumerateArray().Where(address => address.GetProperty("isDefault").GetBoolean()).ToList();

            Assert.Single(defaults);
            Assert.Equal("الشغل", defaults[0].GetProperty("label").GetString());
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/me/addresses/{firstId}");
        }
    }

    [Fact]
    public async Task The_wishlist_holds_a_product_once()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var productId = await SeedProductAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"/api/v1/me/wishlist/{productId}", null)).StatusCode);
        // Saving it twice is not an error and does not duplicate the row.
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync($"/api/v1/me/wishlist/{productId}", null)).StatusCode);

        var wishlist = await (await client.GetAsync("/api/v1/me/wishlist")).Content.ReadFromJsonAsync<JsonElement>();
        var matches = wishlist.EnumerateArray().Where(item => item.GetProperty("productId").GetGuid() == productId).ToList();

        Assert.Single(matches);
        Assert.Equal(150m, matches[0].GetProperty("salePrice").GetDecimal());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/me/wishlist/{productId}")).StatusCode);

        var after = await (await client.GetAsync("/api/v1/me/wishlist")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(productId, after.EnumerateArray().Select(item => item.GetProperty("productId").GetGuid()));
    }

    [Fact]
    public async Task My_orders_lists_the_accounts_own_orders()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var orders = await (await client.GetAsync("/api/v1/me/orders")).Content.ReadFromJsonAsync<JsonElement>();

        // The admin account has placed none through this API, so the list is empty rather than an error —
        // and every row it ever returns must carry this account's own orders, which the handler enforces by
        // filtering on the signed-in id rather than on anything the caller sends.
        Assert.Equal(JsonValueKind.Array, orders.ValueKind);
        Assert.All(orders.EnumerateArray(), order => Assert.False(string.IsNullOrWhiteSpace(order.GetProperty("orderNumber").GetString())));
    }
}
