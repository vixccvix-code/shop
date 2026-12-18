using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shop.Api.IntegrationTests;

/// <summary>T206: the two static pages the product page's third tab reads.</summary>
public sealed class StaticPageTests : IClassFixture<ShopApiFactory>
{
    private readonly ShopApiFactory _factory;

    public StaticPageTests(ShopApiFactory factory) => _factory = factory;

    [Theory]
    [InlineData("shipping", "الشحن والتوصيل")]
    [InlineData("returns", "الاستبدال والاسترجاع")]
    public async Task The_seeded_pages_are_readable_without_a_token(string slug, string title)
    {
        var response = await _factory.CreateClient().GetAsync($"/api/v1/pages/{slug}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(slug, body.GetProperty("slug").GetString());
        Assert.Equal(title, body.GetProperty("titleAr").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("contentAr").GetString()));
    }

    [Fact]
    public async Task An_unknown_page_is_a_404()
    {
        var response = await _factory.CreateClient().GetAsync($"/api/v1/pages/no-such-page-{Guid.NewGuid():N}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("page.not_found", problem.GetProperty("code").GetString());
    }
}
