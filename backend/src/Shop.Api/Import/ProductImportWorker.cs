using MediatR;
using Shop.Application.Catalog.Products.Import;
using Shop.Application.Common.Interfaces;

namespace Shop.Api.Import;

/// <summary>
/// T111: 08's import answers with a job id, so the work happens here rather than inside the request.
/// The queue is in memory (see IProductImportJobStore), which means a restart drops pending jobs.
/// </summary>
public sealed class ProductImportWorker(IServiceScopeFactory scopeFactory, IProductImportJobStore jobs, ILogger<ProductImportWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Idle = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var jobId = jobs.NextQueued();

            if (jobId is null)
            {
                await Task.Delay(Idle, stoppingToken).ConfigureAwait(false);
                continue;
            }

            try
            {
                using var scope = scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();

                await sender.Send(new ProcessProductImportCommand(jobId.Value), stoppingToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Product import job {JobId} failed.", jobId);
                jobs.Update(jobId.Value, ProductImportStatus.Failed, 0, 0, [], DateTimeOffset.UtcNow);
            }
        }
    }
}
