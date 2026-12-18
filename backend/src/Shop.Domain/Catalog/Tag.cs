using Shop.Domain.Common;

namespace Shop.Domain.Catalog;

/// <summary>flash-sale, best-seller, new ... (specs/07-data-model.sql: tags).</summary>
public sealed class Tag : AuditableEntity
{
    public string Code { get; set; } = string.Empty;

    public string NameAr { get; set; } = string.Empty;

    public string? NameEn { get; set; }
}
