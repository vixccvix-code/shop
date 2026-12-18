using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

/// <summary>One row of the admin product list (08: GET /admin/products).</summary>
public sealed record ProductListItem(
    Guid Id,
    string Sku,
    string NameAr,
    string? NameEn,
    string Slug,
    decimal Price,
    decimal SalePrice,
    int DiscountPercent,
    int StockQty,
    int LowStockThreshold,
    ProductStatus Status,
    bool IsFeatured,
    int SalesCount,
    DateTimeOffset CreatedAt);

/// <summary>GET /admin/products/{id}: everything the edit screen needs.</summary>
public sealed record ProductDetail(
    Guid Id,
    string Sku,
    string? Barcode,
    string NameAr,
    string? NameEn,
    string Slug,
    Guid? BrandId,
    string? ShortDescAr,
    string? ShortDescEn,
    string? DescriptionAr,
    string? DescriptionEn,
    IReadOnlyList<ProductSpecification> Specifications,
    decimal Price,
    decimal SalePrice,
    int DiscountPercent,
    DiscountType? DiscountType,
    decimal? DiscountValue,
    DateTimeOffset? DiscountStartsAt,
    DateTimeOffset? DiscountEndsAt,
    int StockQty,
    int LowStockThreshold,
    ProductStatus Status,
    bool IsFeatured,
    int SalesCount,
    IReadOnlyList<Guid> CategoryIds,
    Guid? PrimaryCategoryId,
    IReadOnlyList<Guid> TagIds,
    IReadOnlyList<ProductImageItem> Images,
    string? SeoTitle,
    string? SeoDescription,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ProductImageItem(Guid Id, string Url, string? ThumbUrl, bool IsMain, int SortOrder);

public static class ProductReadModels
{
    public static ProductListItem ToListItem(this Product product) => new(
        product.Id,
        product.Sku,
        product.NameAr,
        product.NameEn,
        product.Slug,
        product.Price,
        product.SalePrice,
        ProductPricing.ComputeDiscountPercent(product.Price, product.SalePrice),
        product.StockQty,
        product.LowStockThreshold,
        product.Status,
        product.IsFeatured,
        product.SalesCount,
        product.CreatedAt);

    public static ProductDetail ToDetail(this Product product) => new(
        product.Id,
        product.Sku,
        product.Barcode,
        product.NameAr,
        product.NameEn,
        product.Slug,
        product.BrandId,
        product.ShortDescAr,
        product.ShortDescEn,
        product.DescriptionAr,
        product.DescriptionEn,
        product.Specifications,
        product.Price,
        product.SalePrice,
        ProductPricing.ComputeDiscountPercent(product.Price, product.SalePrice),
        product.DiscountType,
        product.DiscountValue,
        product.DiscountStartsAt,
        product.DiscountEndsAt,
        product.StockQty,
        product.LowStockThreshold,
        product.Status,
        product.IsFeatured,
        product.SalesCount,
        product.Categories.Select(category => category.CategoryId).ToList(),
        product.Categories.FirstOrDefault(category => category.IsPrimary)?.CategoryId,
        product.Tags.Select(tag => tag.TagId).ToList(),
        product.Images
            .OrderByDescending(image => image.IsMain)
            .ThenBy(image => image.SortOrder)
            .Select(image => new ProductImageItem(image.Id, image.Url, image.ThumbUrl, image.IsMain, image.SortOrder))
            .ToList(),
        product.SeoTitle,
        product.SeoDescription,
        product.CreatedAt,
        product.UpdatedAt);
}
