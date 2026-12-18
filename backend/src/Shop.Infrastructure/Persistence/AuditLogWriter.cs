using Shop.Application.Common.Interfaces;
using Shop.Domain.System;

namespace Shop.Infrastructure.Persistence;

public sealed class AuditLogWriter(ShopDbContext database) : IAuditLogWriter
{
    public async Task WriteAsync(
        Guid? userId,
        string action,
        string entity,
        string? entityId,
        string? changes,
        string? ip,
        CancellationToken cancellationToken)
    {
        database.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Changes = changes,
            Ip = ip,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await database.SaveChangesAsync(cancellationToken);
    }
}
