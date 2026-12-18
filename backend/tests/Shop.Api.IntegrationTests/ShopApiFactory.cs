using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// One factory for every integration test: Development environment, a signing key for JWT,
/// a real PostgreSQL connection string, and the test assembly registered for its probe controllers.
/// </summary>
public sealed class ShopApiFactory : WebApplicationFactory<Program>
{
    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Default")
        ?? "Host=localhost;Port=5433;Database=shop_dev;Username=postgres";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "shop-api-tests",
                ["Jwt:Audience"] = "shop-clients-tests",
                ["Jwt:SigningKey"] = "integration-tests-signing-key-not-for-any-real-use",
                ["ConnectionStrings:Default"] = ConnectionString,
                // The failing statement is worth more than a hypothesis when a test goes red.
                // Serilog reads its level from configuration, so the override has to be on its key.
                ["Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore.Database.Command"] = "Information"
            });
        });

        builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ShopApiFactory).Assembly));
    }
}
