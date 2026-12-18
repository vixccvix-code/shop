using MediatR;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Public;

/// <summary>08: GET /categories/tree — the mega menu's data, active categories only.</summary>
public sealed record PublicCategoryNode(Guid Id, Guid? ParentId, string NameAr, string? NameEn, string Slug, string? ImageUrl, string? Icon, int SortOrder, IReadOnlyList<PublicCategoryNode> Children);

public sealed record PublicCategoryTreeQuery : IRequest<IReadOnlyList<PublicCategoryNode>>;

public sealed record PublicProductImage(string Url, string? ThumbUrl, bool IsMain);

/// <summary>08: GET /products/{slug}. The shipping and returns tabs come from the static pages, not from here.</summary>
public sealed record PublicProduct(
    Guid Id,
    string Sku,
    string NameAr,
    string? NameEn,
    string Slug,
    string? BrandNameAr,
    string? ShortDescAr,
    string? DescriptionAr,
    IReadOnlyList<ProductSpecification> Specifications,
    decimal Price,
    decimal SalePrice,
    int DiscountPercent,
    bool InStock,
    bool LowStock,
    ProductStatus Status,
    IReadOnlyList<PublicProductImage> Images,
    IReadOnlyList<Guid> CategoryIds,
    string? SeoTitle,
    string? SeoDescription,
    IReadOnlyList<ProductCard> Related);

public sealed record GetPublicProductQuery(string Slug) : IRequest<PublicProduct?>;
