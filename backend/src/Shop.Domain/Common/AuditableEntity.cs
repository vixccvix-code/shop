namespace Shop.Domain.Common;

/// <summary>
/// 01 §4 rule 6: entity tables carry id, created_at and updated_at.
/// </summary>
public abstract class AuditableEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
