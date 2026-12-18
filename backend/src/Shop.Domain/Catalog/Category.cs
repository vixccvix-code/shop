using Shop.Domain.Common;

namespace Shop.Domain.Catalog;

public sealed class Category : AuditableEntity
{
    public Guid? ParentId { get; set; }

    public Category? Parent { get; set; }

    public ICollection<Category> Children { get; set; } = new List<Category>();

    public string NameAr { get; set; } = string.Empty;

    public string? NameEn { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public string? Icon { get; set; }

    public int SortOrder { get; set; }

    public bool ShowInMenu { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public bool IsDeleted { get; set; }
}
