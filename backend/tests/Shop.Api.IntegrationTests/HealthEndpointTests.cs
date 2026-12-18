using System.Net;

namespace Shop.Api.IntegrationTests;

public class HealthEndpointTests : IClassFixture<ShopApiFactory>
{
    private readonly ShopApiFactory _factory;

    public HealthEndpointTests(ShopApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_endpoint_returns_healthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", (await response.Content.ReadAsStringAsync()).Trim());
    }

    [Fact]
    public async Task Swagger_document_is_served_in_development()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"Shop API\"", json);
        Assert.Contains("\"openapi\"", json);
        Assert.Contains("\"paths\"", json);
    }
}
