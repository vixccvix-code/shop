using MediatR;
using Shop.Application.Catalog.Products;
using Shop.Application.Common;

namespace Shop.Application.Catalog.Public;

/// <summary>08's ProductCard: what a grid or a carousel shows.</summary>
public sealed record ProductCard(
    Guid Id,
    string Slug,
    string Name,
    string? BrandName,
    string? ImageUrl,
    decimal Price,
    decimal SalePrice,
    int DiscountPercent,
    string StockStatus,
    IReadOnlyList<string> Badges);

public sealed record FacetBrand(Guid Id, string Name, int Count);

public sealed record PublicFacets(
    IReadOnlyList<FacetBrand> Brands,
    decimal MinPrice,
    decimal MaxPrice,
    int Total,
    int OnSale,
    int InStock);

public sealed record PublicProductPage(
    IReadOnlyList<ProductCard> Items,
    int Page,
    int PageSize,
    int Total,
    int TotalPages,
    PublicFacets Facets);

/// <summary>
/// 08: GET /products. The admin list query already carries every filter and sort, so the public one is
/// the same request with the status pinned to published — one implementation, two audiences.
/// </summary>
public sealed record PublicProductListQuery(
    string? Q = null,
    Guid? CategoryId = null,
    string? CategorySlug = null,
    Guid? BrandId = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool? OnSale = null,
    bool? InStock = null,
    string? TagCode = null,
    string Sort = ProductSort.Newest,
    int Page = 1,
    int PageSize = 24) : IRequest<PublicProductPage>
{
    public ProductListQuery ToAdminQuery() => new(
        Q,
        ProductStatusFilter.Published,
        CategoryId,
        CategorySlug,
        BrandId,
        MinPrice,
        MaxPrice,
        OnSale,
        InStock,
        TagCode,
        Sort,
        Page,
        PageSize);
}
