using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shop.Api.IntegrationTests;

/// <summary>T301: /home resolves its sections, and the admin routes behind it write them.</summary>
public sealed class HomeContentTests : IClassFixture<ShopApiFactory>
{
    private readonly ShopApiFactory _factory;

    public HomeContentTests(ShopApiFactory factory) => _factory = factory;

    private static object Banner(string title) => new
    {
        titleAr = title,
        titleEn = (string?)null,
        subtitleAr = "خصم يصل إلى 40%",
        subtitleEn = (string?)null,
        buttonTextAr = "تسوق الآن",
        buttonTextEn = (string?)null,
        imageDesktopUrl = "/uploads/seed/tee-white.webp",
        imageMobileUrl = (string?)null,
        bgToken = "gradient_cool",
        badgeTextAr = "بأسعار تبدأ من 99 ج.م",
        badgeTextEn = (string?)null,
        badgeToken = "danger_soft",
        placement = "hero",
        linkType = "url",
        linkTarget = "/c/sample-tshirts",
        sortOrder = 0,
        startsAt = (DateTimeOffset?)null,
        endsAt = (DateTimeOffset?)null,
        isActive = true
    };

    [Fact]
    public async Task A_banner_is_created_then_resolved_into_the_homepage()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var created = await client.PostAsJsonAsync("/api/v1/admin/banners", Banner("بانر الاختبار"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var banner = await created.Content.ReadFromJsonAsync<JsonElement>();
        var bannerId = banner.GetProperty("id").GetGuid();

        var section = await client.PostAsJsonAsync("/api/v1/admin/home/sections", new
        {
            type = "hero_slider",
            titleAr = "عروض الأسبوع",
            titleEn = (string?)null,
            seeAllLink = "/offers",
            config = $"{{\"bannerIds\":[\"{bannerId}\"],\"autoplayMs\":4000}}",
            sortOrder = 0,
            isVisible = true,
            startsAt = (DateTimeOffset?)null,
            endsAt = (DateTimeOffset?)null
        });
        Assert.Equal(HttpStatusCode.OK, section.StatusCode);
        var sectionId = (await section.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        try
        {
            // The public read must not need a token and must carry the banner already resolved.
            var home = await (await _factory.CreateClient().GetAsync("/api/v1/home")).Content.ReadFromJsonAsync<JsonElement>();
            var found = home.GetProperty("sections").EnumerateArray()
                .FirstOrDefault(item => item.GetProperty("id").GetGuid() == sectionId);

            Assert.NotEqual(JsonValueKind.Undefined, found.ValueKind);
            Assert.Equal("hero_slider", found.GetProperty("type").GetString());
            Assert.Equal(4000, found.GetProperty("autoplayMs").GetInt32());

            var banners = found.GetProperty("banners");
            Assert.Equal(1, banners.GetArrayLength());
            Assert.Equal("بانر الاختبار", banners[0].GetProperty("titleAr").GetString());
            Assert.Equal("gradient_cool", banners[0].GetProperty("bgToken").GetString());
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/admin/home/sections/{sectionId}");
            await client.DeleteAsync($"/api/v1/admin/banners/{bannerId}");
        }
    }

    [Fact]
    public async Task A_product_carousel_resolves_its_products()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var section = await client.PostAsJsonAsync("/api/v1/admin/home/sections", new
        {
            type = "product_carousel",
            titleAr = "وصل حديثًا",
            titleEn = (string?)null,
            seeAllLink = "/new",
            config = "{\"source\":\"newest\",\"limit\":4}",
            sortOrder = 1,
            isVisible = true,
            startsAt = (DateTimeOffset?)null,
            endsAt = (DateTimeOffset?)null
        });

        var sectionId = (await section.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        try
        {
            var home = await (await _factory.CreateClient().GetAsync("/api/v1/home")).Content.ReadFromJsonAsync<JsonElement>();
            var found = home.GetProperty("sections").EnumerateArray().First(item => item.GetProperty("id").GetGuid() == sectionId);

            Assert.True(found.GetProperty("products").GetArrayLength() >= 1);
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/admin/home/sections/{sectionId}");
        }
    }

    [Fact]
    public async Task A_hidden_section_is_not_on_the_public_homepage_but_is_in_the_preview()
    {
        var client = await AdminApiClient.CreateAsync(_factory);

        var section = await client.PostAsJsonAsync("/api/v1/admin/home/sections", new
        {
            type = "html",
            titleAr = "مسودة",
            titleEn = (string?)null,
            seeAllLink = (string?)null,
            config = "{\"html\":\"<p>مخفي</p>\"}",
            sortOrder = 9,
            isVisible = false,
            startsAt = (DateTimeOffset?)null,
            endsAt = (DateTimeOffset?)null
        });

        var sectionId = (await section.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        try
        {
            var home = await (await _factory.CreateClient().GetAsync("/api/v1/home")).Content.ReadFromJsonAsync<JsonElement>();
            Assert.DoesNotContain(sectionId, home.GetProperty("sections").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));

            var preview = await (await client.GetAsync("/api/v1/admin/home/preview")).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Contains(sectionId, preview.GetProperty("sections").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
        }
        finally
        {
            await client.DeleteAsync($"/api/v1/admin/home/sections/{sectionId}");
        }
    }

    [Fact]
    public async Task The_admin_routes_need_their_permission()
    {
        var anonymous = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/admin/banners")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/admin/home/sections")).StatusCode);
    }
}
