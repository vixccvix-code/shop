using Shop.Application.Common.Interfaces;
using Shop.Application.Content;

namespace Shop.Api.Services;

/// <summary>
/// T306's hosted service: every minute it looks for a banner or section window that has just opened or
/// closed, and if one has, it revalidates the storefront so the change appears without waiting for the
/// page's own revalidate window.
/// </summary>
public sealed class ContentScheduleWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<ContentScheduleWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var previous = DateTimeOffset.UtcNow;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(Interval, stoppingToken);

                var now = DateTimeOffset.UtcNow;

                using var scope = scopeFactory.CreateScope();
                var content = scope.ServiceProvider.GetRequiredService<IContentRepository>();
                var revalidator = scope.ServiceProvider.GetRequiredService<IStorefrontRevalidator>();

                var banners = await content.BannersAsync(includeHidden: true, stoppingToken);
                var sections = await content.SectionsAsync(stoppingToken);

                var windows = banners.Select(banner => (banner.StartsAt, banner.EndsAt))
                    .Concat(sections.Select(section => (section.StartsAt, section.EndsAt)))
                    .ToList();

                if (ContentSchedule.AnyBoundaryCrossed(windows, previous, now))
                {
                    logger.LogInformation("A scheduled banner or section changed state; revalidating the homepage.");
                    await revalidator.RevalidateAsync(["home"], stoppingToken);
                }

                previous = now;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                // A failing tick must not kill the worker: the next minute tries again.
                logger.LogWarning(exception, "The content schedule check failed.");
            }
        }
    }
}
