using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T115: the public settings the storefront will read, and the admin write behind the contrast gate.
/// </summary>
public sealed class StoreIdentitySettingsTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;

    private string _originalName = "متجري";
    private string _originalColor = "#1F57BE";
    private string _originalFont = "cairo";

    public StoreIdentitySettingsTests(ShopApiFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        // The public settings publish the English name when there is one, so the original values are
        // read from the admin view, which carries both names.
        var client = await AdminApiClient.CreateAsync(_factory);
        var body = await (await client.GetAsync("/api/v1/admin/settings")).Content.ReadFromJsonAsync<JsonElement>();
        var identity = body.GetProperty("identity");

        _originalName = identity.GetProperty("storeNameAr").GetString() ?? _originalName;
        _originalColor = identity.GetProperty("brandColor").GetString() ?? _originalColor;
        _originalFont = identity.GetProperty("fontFamily").GetString() ?? _originalFont;
    }

    /// <summary>The identity is a single row, so a test that changes it has to put it back.</summary>
    public async Task DisposeAsync()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        await client.PutAsJsonAsync("/api/v1/admin/settings/identity", new
        {
            storeNameAr = _originalName,
            storeNameEn = (string?)null,
            brandColor = _originalColor,
            fontFamily = _originalFont
        });
    }

    private static async Task<JsonElement> PublicAsync(HttpClient client) =>
        await (await client.GetAsync("/api/v1/settings/public")).Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task The_public_settings_carry_the_identity_and_the_derived_scale_without_a_token()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/settings/public");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var identity = body.GetProperty("identity");

        Assert.False(string.IsNullOrWhiteSpace(identity.GetProperty("storeName").GetString()));
        Assert.Matches("^#[0-9A-F]{6}$", identity.GetProperty("brandColor").GetString());
        Assert.Contains(identity.GetProperty("fontFamily").GetString(), new[] { "cairo", "ibm_plex_sans_arabic", "tajawal" });

        var scale = identity.GetProperty("brandScale");
        foreach (var step in new[] { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" })
        {
            Assert.True(scale.TryGetProperty(step, out _), $"the scale is missing {step}");
        }

        // 11 §4.1: brand-600 is the anchor, so the scale and the colour agree by construction.
        Assert.Equal(identity.GetProperty("brandColor").GetString(), scale.GetProperty("600").GetString());
    }

    [Fact]
    public async Task The_admin_routes_need_a_token()
    {
        var anonymous = await _factory.CreateClient().GetAsync("/api/v1/admin/settings");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task A_colour_that_fails_the_gate_is_a_422_with_the_rules_and_a_suggestion()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var response = await client.PutAsJsonAsync("/api/v1/admin/settings/identity", new
        {
            storeNameAr = "متجري",
            storeNameEn = (string?)null,
            brandColor = "#FFEB3B",
            fontFamily = "cairo"
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("identity.contrast_failed", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("rules").GetArrayLength() >= 5);
        Assert.Matches("^#[0-9A-F]{6}$", problem.GetProperty("suggestedBrandColor").GetString());
    }

    [Fact]
    public async Task The_preview_derives_the_same_scale_as_the_save_and_writes_nothing()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var before = await PublicAsync(_factory.CreateClient());

        var preview = await client.PostAsJsonAsync(
            "/api/v1/admin/settings/identity/preview",
            new { brandColor = "#1F57BE", fontFamily = "cairo" });

        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var body = await preview.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("contrast").GetProperty("pass").GetBoolean());
        Assert.Equal("#1F57BE", body.GetProperty("brandScale").GetProperty("600").GetString());

        var after = await PublicAsync(_factory.CreateClient());
        Assert.Equal(before.GetProperty("identity").GetProperty("brandColor").GetString(), after.GetProperty("identity").GetProperty("brandColor").GetString());
    }

    [Fact]
    public async Task A_save_writes_the_identity_an_audit_row_and_invalidates_the_public_cache()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var saved = await client.PutAsJsonAsync("/api/v1/admin/settings/identity", new
        {
            storeNameAr = "متجر الاختبار",
            storeNameEn = "Test store",
            brandColor = "#1F57BE",
            fontFamily = "tajawal"
        });

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var identity = await saved.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("tajawal", identity.GetProperty("fontFamily").GetString());

        // The cache was filled by the earlier reads in this class, so this proves it was invalidated.
        var published = await PublicAsync(_factory.CreateClient());
        Assert.Equal("tajawal", published.GetProperty("identity").GetProperty("fontFamily").GetString());

        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<Shop.Infrastructure.Persistence.ShopDbContext>();

        // Scoped to this save rather than to the newest store_identity row: another test class saving the
        // identity in parallel would otherwise be the row this reads.
        var identityChanges = await database.AuditLogs
            .Where(log => log.Entity == "store_identity")
            .OrderByDescending(log => log.Id)
            .Select(log => new { log.Action, log.Changes })
            .ToListAsync();

        // changes is jsonb, so the row this test wrote is found by its own marker rather than by position:
        // another test class saving the identity in parallel would otherwise be the newest row.
        var audit = identityChanges.FirstOrDefault(row => row.Changes.Contains("tajawal"));

        Assert.NotNull(audit);
        Assert.Equal("update", audit!.Action);
        Assert.Contains("before", audit.Changes);
    }
}
