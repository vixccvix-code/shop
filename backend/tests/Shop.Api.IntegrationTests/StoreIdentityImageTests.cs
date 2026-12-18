using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace Shop.Api.IntegrationTests;

/// <summary>T115: the logo and favicon uploads, their limits and the sanitising they rely on.</summary>
public sealed class StoreIdentityImageTests : IClassFixture<ShopApiFactory>, IAsyncLifetime
{
    private readonly ShopApiFactory _factory;
    private string? _originalLogo;
    private string? _originalSquare;
    private string? _originalFavicon;

    public StoreIdentityImageTests(ShopApiFactory factory) => _factory = factory;

    public async Task InitializeAsync()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        var body = await (await client.GetAsync("/api/v1/admin/settings")).Content.ReadFromJsonAsync<JsonElement>();
        var identity = body.GetProperty("identity");

        _originalLogo = identity.GetProperty("logoUrl").GetString();
        _originalSquare = identity.GetProperty("logoSquareUrl").GetString();
        _originalFavicon = identity.GetProperty("faviconUrl").GetString();
    }

    /// <summary>The identity is one row, so whatever these tests set has to be put back.</summary>
    public async Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<Shop.Infrastructure.Persistence.ShopDbContext>();
        var identity = database.StoreIdentities.Single();

        identity.LogoUrl = _originalLogo;
        identity.LogoSquareUrl = _originalSquare;
        identity.FaviconUrl = _originalFavicon;
        identity.UpdatedAt = DateTimeOffset.UtcNow;

        await database.SaveChangesAsync();
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { Color = SKColors.DarkBlue };
            canvas.DrawRect(0, 0, width, height / 2, paint);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    private static MultipartFormDataContent File(byte[] content, string name, string contentType)
    {
        var form = new MultipartFormDataContent();
        var part = new ByteArrayContent(content);
        part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(part, "file", name);

        return form;
    }

    [Fact]
    public async Task A_png_logo_is_stored_with_a_derived_square()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var response = await client.PostAsync(
            "/api/v1/admin/settings/identity/logo",
            File(Png(1200, 400), "logo.png", "image/png"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.EndsWith(".png", body.GetProperty("logoUrl").GetString());
        // 11 §2: the square variant is derived from the logo, not uploaded.
        Assert.EndsWith("square.webp", body.GetProperty("logoSquareUrl").GetString());
    }

    [Fact]
    public async Task An_svg_logo_is_sanitised_before_it_is_stored()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert('x')</script><rect width=\"8\" height=\"8\" fill=\"#1F57BE\"/></svg>";

        var response = await client.PostAsync(
            "/api/v1/admin/settings/identity/logo",
            File(Encoding.UTF8.GetBytes(svg), "logo.svg", "image/svg+xml"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var url = body.GetProperty("logoUrl").GetString()!;

        // Read it back through the storage abstraction, so the test does not need to know the root.
        using var scope = _factory.Services.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<Shop.Application.Common.Interfaces.IFileStorage>();
        await using var stored = await storage.OpenReadAsync(storage.PathFromUrl(url)!, CancellationToken.None);
        var text = await new StreamReader(stored!).ReadToEndAsync();

        Assert.DoesNotContain("script", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<rect", text);
    }

    [Fact]
    public async Task A_favicon_over_the_limit_is_refused_with_its_own_code()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // 11 §2 caps a favicon at 100KB.
        var oversized = new byte[120 * 1024];
        Png(64, 64).CopyTo(oversized, 0);

        var response = await client.PostAsync(
            "/api/v1/admin/settings/identity/favicon",
            File(oversized, "favicon.png", "image/png"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("identity.favicon_invalid", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Removing_the_logo_puts_the_wordmark_back()
    {
        var client = await AdminApiClient.CreateAsync(_factory);
        await client.PostAsync("/api/v1/admin/settings/identity/logo", File(Png(400, 400), "logo.png", "image/png"));

        var removed = await client.DeleteAsync("/api/v1/admin/settings/identity/logo");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var body = await (await client.GetAsync("/api/v1/admin/settings")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("identity").GetProperty("logoUrl").ValueKind);
    }
}
