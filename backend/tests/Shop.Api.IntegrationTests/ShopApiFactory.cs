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
    public static string ConnectionString
    {
        get
        {
            var configured = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
                ?? "Host=localhost;Port=5433;Database=shop_dev;Username=postgres";

            // A hundred concurrent orders otherwise open a hundred connections and Postgres answers 53300.
            // A bounded pool makes the requests queue for a connection, which is the race the test wants to
            // create — the database's own limit should not be what decides the result.
            return configured.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase)
                ? configured
                : $"{configured};Maximum Pool Size=80";
        }
    }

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
                // A GET that answers 500 under load was the shape of two unexplained failures: forty test
                // classes in parallel, each opening its own context, against a pool of twenty connections.
                ["Serilog:MinimumLevel:Override:Microsoft.AspNetCore"] = "Warning",
                // Every test signs in at least once. The limiter is proved on purpose in SecurityTests, with a
                // host of its own and a limit of three; the rest of the suite must not be what it measures.
                ["Auth:RateLimit:PermitLimit"] = "10000",
                ["Contact:RateLimit:PermitLimit"] = "10000",
                // The failing statement is worth more than a hypothesis when a test goes red.
                // Serilog reads its level from configuration, so the override has to be on its key.
                ["Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore.Database.Command"] = "Information"
            });
        });

        builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ShopApiFactory).Assembly));
    }
}
