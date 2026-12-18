using Shop.Domain.Common;

namespace Shop.Domain.Catalog;

public sealed class Brand : AuditableEntity
{
    public string NameAr { get; set; } = string.Empty;

    public string? NameEn { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public bool IsDeleted { get; set; }
}
