using Microsoft.Extensions.Diagnostics.HealthChecks;
using Shop.Application.Common.Interfaces;

namespace Shop.Api.Health;

/// <summary>
/// 06 §5 asks /health to cover the database and the storage. T004 could only do the database, since
/// storage did not exist yet; T103 brings the interface, so the second half lands here.
/// </summary>
public sealed class StorageHealthCheck(IFileStorageHealth storage) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var writable = await storage.IsWritableAsync(cancellationToken);

        return writable
            ? HealthCheckResult.Healthy("File storage is writable.")
            : HealthCheckResult.Unhealthy("File storage is not writable.");
    }
}
