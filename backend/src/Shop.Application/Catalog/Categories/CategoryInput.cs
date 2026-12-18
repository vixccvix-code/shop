namespace Shop.Application.Catalog.Categories;

public sealed record CategoryInput(
    Guid? ParentId,
    string NameAr,
    string? NameEn,
    string Slug,
    string? ImageUrl,
    string? Icon,
    bool ShowInMenu,
    bool IsActive,
    string? SeoTitle,
    string? SeoDescription);
