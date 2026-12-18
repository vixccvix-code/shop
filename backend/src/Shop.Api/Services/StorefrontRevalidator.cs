using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shop.Application.Common.Interfaces;

namespace Shop.Api.Services;

/// <summary>
/// 11 §5.3: POST {STOREFRONT_URL}/internal/revalidate with the settings tag and the shared secret.
/// When no storefront is configured — which is the case until Phase 2 builds it — this does nothing and
/// says so in the log rather than failing the save.
/// </summary>
public sealed class StorefrontRevalidator(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<StorefrontRevalidator> logger) : IStorefrontRevalidator
{
    public async Task RevalidateAsync(IReadOnlyList<string> tags, CancellationToken cancellationToken)
    {
        var baseUrl = configuration["Storefront:BaseUrl"];
        var secret = configuration["Storefront:RevalidateSecret"];

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            logger.LogInformation("No storefront configured, so the revalidation was skipped.");
            return;
        }

        try
        {
            var client = httpClientFactory.CreateClient(nameof(StorefrontRevalidator));
            logger.LogInformation("Revalidating {Tags} on the storefront at {BaseUrl}.", string.Join(',', tags), baseUrl);
            await client.PostAsJsonAsync(
                $"{baseUrl.TrimEnd('/')}/internal/revalidate",
                new { tags, secret },
                cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // The save already happened; a storefront that is down must not turn it into a failure.
            logger.LogWarning(exception, "The storefront did not accept the revalidation.");
        }
    }
}
