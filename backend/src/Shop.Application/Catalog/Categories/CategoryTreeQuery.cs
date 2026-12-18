using MediatR;

namespace Shop.Application.Catalog.Categories;

/// <summary>08: GET /admin/categories answers with the tree, so children come nested.</summary>
public sealed record CategoryNode(
    Guid Id,
    Guid? ParentId,
    string NameAr,
    string? NameEn,
    string Slug,
    string? ImageUrl,
    string? Icon,
    int SortOrder,
    bool ShowInMenu,
    bool IsActive,
    IReadOnlyList<CategoryNode> Children);

public sealed record CategoryTreeQuery : IRequest<IReadOnlyList<CategoryNode>>;
