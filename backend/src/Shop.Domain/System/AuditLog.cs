namespace Shop.Domain.System;

/// <summary>
/// 07's audit_logs: an append-only record of every change, with a bigserial key because 01 §4 rule 1
/// exempts this high-volume append-only table from the uuid convention. No updated_at (01 §4 rule 3).
/// </summary>
public sealed class AuditLog
{
    public long Id { get; set; }

    public Guid? UserId { get; set; }

    /// <summary>create, update, delete or status_change, per 07's comment.</summary>
    public string Action { get; set; } = string.Empty;

    public string Entity { get; set; } = string.Empty;

    public string? EntityId { get; set; }

    public string? Changes { get; set; }

    public string? Ip { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
