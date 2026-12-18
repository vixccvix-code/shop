using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Api.IntegrationTests;

public class ApiVersioningTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiVersioningTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(ApiVersionProbeController).Assembly));
        });
    }

    [Fact]
    public async Task Versioned_route_answers_under_api_v1()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/v1/version-probe");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Same_route_without_the_version_segment_does_not_exist()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/version-probe");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_lists_the_versioned_path_only()
    {
        var client = _factory.CreateClient();

        var json = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/v1/version-probe", json);
        Assert.DoesNotContain("\"/version-probe\"", json);
    }
}
