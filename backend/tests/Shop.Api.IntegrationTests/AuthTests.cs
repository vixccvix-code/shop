using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shop.Infrastructure.Identity;

namespace Shop.Api.IntegrationTests;

public class AuthTests : IClassFixture<ShopApiFactory>
{
    private const string AdminEmail = "t005-admin@shop.local";
    private const string AdminPassword = "T005-Passw0rd!";
    private const string NobodyEmail = "t005-nobody@shop.local";
    private const string NobodyPassword = "T005-Passw0rd!";

    private readonly ShopApiFactory _factory;

    public AuthTests(ShopApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_returns_an_access_token_and_sets_an_http_only_refresh_cookie()
    {
        await EnsureUserAsync(AdminEmail, AdminPassword, SeedData.Admin);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("accessToken").GetString()));
        Assert.Equal(AdminEmail, body.GetProperty("user").GetProperty("email").GetString());

        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("shop_refresh=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_401_with_a_stable_code()
    {
        await EnsureUserAsync(AdminEmail, AdminPassword, SeedData.Admin);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = "definitely-wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.invalid_credentials", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token()
    {
        await EnsureUserAsync(AdminEmail, AdminPassword, SeedData.Admin);
        var client = _factory.CreateClient();

        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });
        var firstCookie = CookieValue(login);

        var refresh = await client.PostAsync("/api/v1/auth/refresh", content: null);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        var secondCookie = CookieValue(refresh);
        Assert.NotEqual(firstCookie, secondCookie);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        await EnsureUserAsync(AdminEmail, AdminPassword, SeedData.Admin);
        var client = _factory.CreateClient();

        await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });

        var logout = await client.PostAsync("/api/v1/auth/logout", content: null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        // The cookie the client still holds must no longer work.
        var refresh = await client.PostAsync("/api/v1/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Permission_policy_blocks_anonymous_and_users_without_the_permission()
    {
        await EnsureUserAsync(AdminEmail, AdminPassword, SeedData.Admin);
        await EnsureUserAsync(NobodyEmail, NobodyPassword, role: null);

        var anonymous = await _factory.CreateClient().GetAsync("/api/v1/permission-probe");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var admin = _factory.CreateClient();
        var adminLogin = await admin.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });
        admin.DefaultRequestHeaders.Authorization = Bearer(await AccessTokenAsync(adminLogin));
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/permission-probe")).StatusCode);

        var nobody = _factory.CreateClient();
        var nobodyLogin = await nobody.PostAsJsonAsync("/api/v1/auth/login", new { email = NobodyEmail, password = NobodyPassword });
        nobody.DefaultRequestHeaders.Authorization = Bearer(await AccessTokenAsync(nobodyLogin));
        Assert.Equal(HttpStatusCode.Forbidden, (await nobody.GetAsync("/api/v1/permission-probe")).StatusCode);
    }

    private static System.Net.Http.Headers.AuthenticationHeaderValue Bearer(string token) =>
        new("Bearer", token);

    private static async Task<string> AccessTokenAsync(HttpResponseMessage loginResponse)
    {
        var body = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("accessToken").GetString()!;
    }

    private static string CookieValue(HttpResponseMessage response)
    {
        var header = response.Headers.GetValues("Set-Cookie").First();
        return header.Split(';')[0];
    }

    private async Task EnsureUserAsync(string email, string password, string? role)
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = now,
            UpdatedAt = now
        };

        var created = await users.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

        if (role is not null)
        {
            var inRole = await users.AddToRoleAsync(user, role);
            Assert.True(inRole.Succeeded, string.Join("; ", inRole.Errors.Select(e => e.Description)));
        }
    }
}
