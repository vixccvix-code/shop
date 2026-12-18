using MediatR;
using Shop.Application.Common;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// 08-api-contract.md: GET /admin/products with its filters, sorting and pagination. The storefront
/// list uses the same shape later; the only admin-specific filter here is Status.
/// </summary>
public sealed record ProductListQuery(
    string? Q = null,
    ProductStatusFilter? Status = null,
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
    int PageSize = 20) : IRequest<PagedResult<ProductListItem>>;

/// <summary>08 lists sort=newest|price_asc|price_desc|discount|best_selling.</summary>
public static class ProductSort
{
    public const string Newest = "newest";
    public const string PriceAsc = "price_asc";
    public const string PriceDesc = "price_desc";
    public const string Discount = "discount";
    public const string BestSelling = "best_selling";

    public static readonly string[] All = [Newest, PriceAsc, PriceDesc, Discount, BestSelling];
}

public enum ProductStatusFilter
{
    Draft,
    Published
}
