using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T601. Every rule here is asserted against the running app, not read back from configuration: a header that
/// is configured and not sent, or a limit that is set and not enforced, is worse than none because it is
/// believed.
/// </summary>
public sealed class SecurityTests : IClassFixture<ShopApiFactory>
{
    private readonly ShopApiFactory _factory;

    public SecurityTests(ShopApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_normal_answer_carries_the_security_headers()
    {
        var response = await _factory.CreateClient().GetAsync("/api/v1/settings/public");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());

        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'none'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);

        Assert.Contains("camera=()", response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task A_refused_request_carries_them_too()
    {
        // A 401 is the answer an attacker looks at most often; it must not be the one without the headers.
        var response = await _factory.CreateClient().GetAsync("/api/v1/admin/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }

    [Fact]
    public async Task Sign_in_is_rate_limited_after_a_few_attempts()
    {
        // A host of its own with a limit of three, so the assertion is about the limiter rather than about how
        // many times the rest of the suite happened to sign in.
        // ConfigureAppConfiguration, not UseSetting: the factory's own in-memory values are added after host
        // settings, so only a later source can lower the limit this host starts with.
        using var limited = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Auth:RateLimit:PermitLimit"] = "3" })));
        var client = limited.CreateClient();
        var codes = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 6; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = "nobody@shop.local", password = "wrong-password" });
            codes.Add(response.StatusCode);
        }

        // The first attempts answer as they should; the later ones are refused by the limiter, not by the
        // password check. Without this the endpoint is a password guesser with a fast oracle.
        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
        Assert.True(codes.Count(code => code == HttpStatusCode.TooManyRequests) >= 2);
    }

    [Fact]
    public async Task The_contact_form_is_rate_limited()
    {
        using var limited = _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Contact:RateLimit:PermitLimit"] = "2" })));
        var client = limited.CreateClient();
        var codes = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 6; attempt++)
        {
            var response = await client.PostAsJsonAsync("/api/v1/contact", new
            {
                name = $"محدود {attempt}",
                phone = (string?)null,
                email = (string?)null,
                message = "رسالة للاختبار"
            });

            codes.Add(response.StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, codes);
    }

    [Fact]
    public async Task Cors_allows_the_apps_origins_and_not_another_site()
    {
        var client = _factory.CreateClient();

        var allowed = new HttpRequestMessage(HttpMethod.Options, "/api/v1/products");
        allowed.Headers.Add("Origin", "http://localhost:3000");
        allowed.Headers.Add("Access-Control-Request-Method", "GET");
        var allowedResponse = await client.SendAsync(allowed);

        Assert.True(allowedResponse.Headers.Contains("Access-Control-Allow-Origin"));

        var foreign = new HttpRequestMessage(HttpMethod.Options, "/api/v1/products");
        foreign.Headers.Add("Origin", "https://not-our-shop.example");
        foreign.Headers.Add("Access-Control-Request-Method", "GET");
        var foreignResponse = await client.SendAsync(foreign);

        Assert.False(foreignResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task A_product_image_upload_refuses_a_file_that_is_not_an_image()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        // A product to attach the image to, so the refusal is about the bytes and not about a missing product.
        var category = await client.PostAsJsonAsync("/api/v1/admin/categories", new
        {
            parentId = (Guid?)null,
            nameAr = "قسم لاختبار الرفع",
            nameEn = "Upload test",
            slug = $"t601-{Guid.NewGuid():N}"[..18],
            showInMenu = false,
            isActive = true
        });
        var categoryId = (await category.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var product = await client.PostAsJsonAsync("/api/v1/admin/products", AdminApiClient.ProductBody(categoryId));
        var productId = (await product.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        try
        {
            using var content = new MultipartFormDataContent();
            var fake = new ByteArrayContent(Encoding.UTF8.GetBytes("not an image at all"));
            fake.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
            content.Add(fake, "file", "photo.png");

            var response = await client.PostAsync($"/api/v1/admin/products/{productId}/images", content);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("image.invalid", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/admin/products/{productId}");
            await client.DeleteAsync($"/api/v1/admin/categories/{categoryId}");
        }
    }

    [Fact]
    public async Task An_upload_over_the_size_limit_is_refused_before_it_is_read()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        using var content = new MultipartFormDataContent();
        // Eleven megabytes against the endpoint's ten: the refusal has to come from the limit, not from the
        // decoder having to chew through the whole body first.
        var big = new ByteArrayContent(new byte[11 * 1024 * 1024]);
        big.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        content.Add(big, "desktop", "huge.png");

        var response = await client.PostAsync("/api/v1/admin/banners/upload", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task An_upload_that_is_not_an_image_is_refused_whatever_it_is_named()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        using var content = new MultipartFormDataContent();
        var fake = new ByteArrayContent(Encoding.UTF8.GetBytes("<html><script>alert('x')</script></html>"));
        fake.Headers.ContentType = MediaTypeHeaderValue.Parse("image/png");
        content.Add(fake, "desktop", "banner.png");

        var response = await client.PostAsync("/api/v1/admin/banners/upload", content);

        // The name says png; the bytes are a script. The extension check alone would have stored and served it.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("banner.image_invalid", problem.GetProperty("code").GetString());
    }
}
