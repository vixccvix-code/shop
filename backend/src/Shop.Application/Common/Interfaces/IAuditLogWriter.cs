namespace Shop.Application.Common.Interfaces;

/// <summary>
/// 02 §US-A9 asks for an activity log on every change, and 07 gives it the audit_logs table. The write
/// path is an interface so the middleware that calls it does not need the DbContext.
/// </summary>
public interface IAuditLogWriter
{
    Task WriteAsync(
        Guid? userId,
        string action,
        string entity,
        string? entityId,
        string? changes,
        string? ip,
        CancellationToken cancellationToken);
}
