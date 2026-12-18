using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T505: the staff accounts and the permission matrix. The interesting cases are the refusals — a staff
/// account may not touch users, and a permission nobody grants cannot be written into a role.
/// </summary>
public sealed class StaffAdminTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly string _email = $"t505-{Guid.NewGuid():N}"[..20] + "@shop.local";
    private Guid _userId;
    private Guid _staffRoleId;
    private List<string> _staffPermissions = [];

    public StaffAdminTests(ShopApiFactory factory) => _factory = factory;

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
        _staffRoleId = await database.Roles.Where(role => role.NormalizedName == "STAFF").Select(role => role.Id).FirstAsync();
        _staffPermissions = await database.RolePermissions.Where(entry => entry.RoleId == _staffRoleId).Select(entry => entry.Permission).ToListAsync();
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.UserRoles.Where(entry => entry.UserId == _userId).ExecuteDeleteAsync();
        await database.Users.Where(user => user.Id == _userId).ExecuteDeleteAsync();

        // The role's permissions are restored exactly as they were: a test that leaves a role widened changes
        // what every later run is allowed to do.
        await database.RolePermissions.Where(entry => entry.RoleId == _staffRoleId).ExecuteDeleteAsync();
        foreach (var permission in _staffPermissions)
        {
            await database.RolePermissions.AddAsync(new Shop.Infrastructure.Identity.RolePermission { RoleId = _staffRoleId, Permission = permission });
        }

        await database.SaveChangesAsync();
    }

    [Fact]
    public async Task An_admin_creates_a_staff_account_and_reads_it_back()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var created = await client.PostAsJsonAsync("/api/v1/admin/users", new
        {
            name = "موظف جديد",
            email = _email,
            password = "T505-Passw0rd!",
            roleId = _staffRoleId
        });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        _userId = body.GetProperty("id").GetGuid();

        Assert.Equal("Staff", body.GetProperty("role").GetString());
        Assert.True(body.GetProperty("isActive").GetBoolean());

        var list = await (await client.GetAsync("/api/v1/admin/users")).Content.ReadFromJsonAsync<JsonElement>();
        var mine = list.EnumerateArray().FirstOrDefault(row => row.GetProperty("id").GetGuid() == _userId);
        Assert.Equal(_email, mine.GetProperty("email").GetString());

        // The new account can sign in with the password it was given.
        var signIn = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email = _email, password = "T505-Passw0rd!" });
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
    }

    [Fact]
    public async Task A_staff_account_cannot_reach_the_users_screen()
    {
        var admin = await AdminApiClient.CreateAsync(_factory);
        var created = await admin.PostAsJsonAsync("/api/v1/admin/users", new { name = "موظف", email = _email, password = "T505-Passw0rd!", roleId = _staffRoleId });
        _userId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var signIn = await _factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { email = _email, password = "T505-Passw0rd!" });
        var tokens = await signIn.Content.ReadFromJsonAsync<JsonElement>();

        var staff = _factory.CreateClient();
        staff.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokens.GetProperty("accessToken").GetString());

        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/admin/roles")).StatusCode);
    }

    [Fact]
    public async Task The_permission_matrix_lists_every_permission_and_refuses_an_invented_one()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var all = await (await client.GetAsync("/api/v1/admin/permissions")).Content.ReadFromJsonAsync<JsonElement>();
        var names = all.EnumerateArray().Select(entry => entry.GetString()).ToList();

        Assert.Contains("orders.manage", names);
        Assert.Contains("users.write", names);

        var updated = await client.PutAsJsonAsync($"/api/v1/admin/roles/{_staffRoleId}/permissions", new
        {
            permissions = new[] { "orders.read", "products.read", "made.up.permission" }
        });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var role = (await updated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("permissions").EnumerateArray().Select(entry => entry.GetString()).ToList();

        Assert.Equal(2, role.Count);
        Assert.DoesNotContain("made.up.permission", role);
    }

    [Fact]
    public async Task The_users_screen_needs_a_session()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/users")).StatusCode);
    }
}
