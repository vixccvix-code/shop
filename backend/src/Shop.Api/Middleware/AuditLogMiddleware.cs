using System.Text;
using System.Text.Json;
using Shop.Application.Common.Interfaces;

namespace Shop.Api.Middleware;

/// <summary>
/// T112: every successful admin mutation is recorded in 07's audit_logs — who, what action, which
/// entity, which id, a compact copy of the body and the caller's address.
///
/// Only 2xx answers are written: an attempt that was refused did not change anything, and logging
/// refusals as changes would make the log lie. File uploads keep their size but not their bytes.
/// </summary>
public sealed class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    private const int MaxBodyLength = 4000;

    private static readonly HashSet<string> Mutating = ["POST", "PUT", "PATCH", "DELETE"];

    public async Task InvokeAsync(HttpContext context, IAuditLogWriter auditLog, ICurrentUser currentUser)
    {
        if (!ShouldAudit(context))
        {
            await next(context);
            return;
        }

        context.Request.EnableBuffering();

        var body = await ReadBodyAsync(context.Request);

        await next(context);

        if (context.Response.StatusCode is < 200 or >= 300)
        {
            return;
        }

        try
        {
            var (entity, entityId) = ResolveTarget(context.Request.Path);

            await auditLog.WriteAsync(
                currentUser.UserId,
                ResolveAction(context.Request.Method, context.Request.Path),
                entity,
                entityId,
                body,
                context.Connection.RemoteIpAddress?.ToString(),
                context.RequestAborted);
        }
        catch (Exception exception)
        {
            // The change already happened; a failed audit write must not turn it into a 500.
            logger.LogError(exception, "Could not write the audit row for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
    }

    private static bool ShouldAudit(HttpContext context) =>
        Mutating.Contains(context.Request.Method)
        && context.Request.Path.StartsWithSegments("/api/v1/admin");

    private static async Task<string?> ReadBodyAsync(HttpRequest request)
    {
        if (request.ContentType?.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase) == true)
        {
            return null;
        }

        request.Body.Position = 0;
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        var text = await reader.ReadToEndAsync();
        request.Body.Position = 0;

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // Stored as jsonb, so a body that is not JSON is wrapped rather than rejected by the database.
        return text.Length > MaxBodyLength ? text[..MaxBodyLength] : text;
    }

    /// <summary>/api/v1/admin/products/{id}/images → ("products", "{id}").</summary>
    private static (string Entity, string? EntityId) ResolveTarget(PathString path)
    {
        var segments = path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? [];
        var adminIndex = Array.FindIndex(segments, segment => segment.Equals("admin", StringComparison.OrdinalIgnoreCase));

        if (adminIndex < 0 || adminIndex + 1 >= segments.Length)
        {
            return ("unknown", null);
        }

        var entity = segments[adminIndex + 1];
        var entityId = adminIndex + 2 < segments.Length && Guid.TryParse(segments[adminIndex + 2], out var id)
            ? id.ToString()
            : null;

        return (entity, entityId);
    }

    private static string ResolveAction(string method, PathString path) =>
        method switch
        {
            "POST" => "create",
            "PUT" or "PATCH" when path.Value?.Contains("/status", StringComparison.OrdinalIgnoreCase) == true => "status_change",
            "PUT" or "PATCH" => "update",
            "DELETE" => "delete",
            _ => method.ToLowerInvariant()
        };
}
