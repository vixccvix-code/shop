using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T504: the static pages and the contact messages. The pages are read by the storefront's footer and the
/// product page's tabs, and the contact form is the one public write besides the order — so these tests care
/// about the refusals as much as the happy path.
/// </summary>
public sealed class StaticPagesTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private readonly string _slug = $"t504-{Guid.NewGuid():N}"[..16];
    private Guid _messageId;

    public StaticPagesTests(ShopApiFactory factory) => _factory = factory;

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
        await database.StaticPages.Where(page => page.Slug == _slug).ExecuteDeleteAsync();
        await database.ContactMessages.Where(message => message.Id == _messageId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task A_page_is_created_edited_and_deleted()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var created = await client.PostAsJsonAsync("/api/v1/admin/pages", new
        {
            slug = _slug,
            titleAr = "سياسة الاستبدال",
            titleEn = "Returns",
            contentAr = "<p>خلال ١٤ يوم.</p>",
            contentEn = (string?)null,
            isPublished = true
        });

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        // The slug is taken now, and a second page with it is refused rather than silently replacing the first.
        var duplicate = await client.PostAsJsonAsync("/api/v1/admin/pages", new { slug = _slug, titleAr = "أخرى", titleEn = (string?)null, contentAr = (string?)null, contentEn = (string?)null, isPublished = true });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var updated = await client.PutAsJsonAsync($"/api/v1/admin/pages/{_slug}", new
        {
            slug = _slug,
            titleAr = "سياسة الاستبدال والاسترجاع",
            titleEn = (string?)null,
            contentAr = "<p>خلال ٣٠ يوم.</p>",
            contentEn = (string?)null,
            isPublished = false
        });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var page = await (await client.GetAsync($"/api/v1/admin/pages/{_slug}")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("سياسة الاستبدال والاسترجاع", page.GetProperty("titleAr").GetString());
        Assert.False(page.GetProperty("isPublished").GetBoolean());

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/v1/admin/pages/{_slug}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/admin/pages/{_slug}")).StatusCode);
    }

    [Fact]
    public async Task The_contact_form_stores_a_message_an_admin_can_read()
    {
        // Its own marker, because "the newest message" is another class's message when they run together.
        var marker = $"عميل بيسأل {_slug}";

        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/contact", new
        {
            name = marker,
            phone = "01100000066",
            email = "asker@example.com",
            message = "المنتج بيوصل إمتى؟"
        });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        await using var database = NewContext();
        var message = await database.ContactMessages.FirstAsync(entry => entry.Name == marker);
        _messageId = message.Id;

        Assert.Equal(marker, message.Name);
        Assert.False(message.IsRead);

        var client = await AdminApiClient.CreateAsync(_factory);
        var list = await (await client.GetAsync("/api/v1/admin/contact-messages")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Contains(message.Id, list.EnumerateArray().Select(row => row.GetProperty("id").GetGuid()));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"/api/v1/admin/contact-messages/{message.Id}/read", null)).StatusCode);

        await using var after = NewContext();
        Assert.True(await after.ContactMessages.Where(entry => entry.Id == message.Id).Select(entry => entry.IsRead).FirstAsync());
    }

    [Fact]
    public async Task The_contact_block_is_saved_and_read_back()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var saved = await client.PutAsJsonAsync("/api/v1/admin/settings/contact", new
        {
            phone = "01000000000",
            whatsApp = "01100000000",
            email = "hello@shop.local",
            address = "القاهرة، مدينة نصر",
            workingHours = "من ١٠ صباحًا إلى ١٠ مساءً"
        });

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var read = await (await client.GetAsync("/api/v1/admin/settings/contact")).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("01000000000", read.GetProperty("phone").GetString());
        Assert.Equal("hello@shop.local", read.GetProperty("email").GetString());

        // A blank field is stored as absent rather than as an empty string the footer would render as a gap.
        var cleared = await client.PutAsJsonAsync("/api/v1/admin/settings/contact", new
        {
            phone = "  ",
            whatsApp = (string?)null,
            email = (string?)null,
            address = (string?)null,
            workingHours = (string?)null
        });

        var after = (await cleared.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("phone").GetString();
        Assert.Null(after);

        // The footer reads the same block without a session: it is what the storefront renders.
        var publicRead = await _factory.CreateClient().GetAsync("/api/v1/settings/contact");
        Assert.Equal(HttpStatusCode.OK, publicRead.StatusCode);

        await using var database = NewContext();
        await database.StoreSettings.Where(setting => setting.Key == "contact").ExecuteDeleteAsync();
    }

    [Fact]
    public async Task An_empty_contact_message_is_refused()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/api/v1/contact", new { name = "", phone = (string?)null, email = (string?)null, message = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_page_admin_needs_a_session_while_the_contact_form_does_not()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/pages")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/admin/contact-messages")).StatusCode);
    }
}
