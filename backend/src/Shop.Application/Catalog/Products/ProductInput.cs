using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

public sealed record ProductSpecificationInput(string LabelAr, string ValueAr, string? LabelEn, string? ValueEn);

/// <summary>08-api-contract.md product body: the discount is a type plus a value plus an optional window.</summary>
public sealed record ProductDiscountInput(
    DiscountType Type,
    decimal Value,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt);

public sealed record ProductInput(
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
    IReadOnlyList<ProductSpecificationInput> Specifications,
    decimal Price,
    ProductDiscountInput? Discount,
    int StockQty,
    int LowStockThreshold,
    ProductStatus Status,
    IReadOnlyList<Guid> CategoryIds,
    Guid? PrimaryCategoryId,
    IReadOnlyList<Guid> TagIds,
    string? SeoTitle,
    string? SeoDescription)
{
    /// <summary>Builds the entity and sets the server-computed sale price (T102).</summary>
    public Product ToEntity(Guid id)
    {
        var now = DateTimeOffset.UtcNow;

        var product = new Product
        {
            Id = id,
            CreatedAt = now,
            UpdatedAt = now,
            Sku = Sku.Trim(),
            Barcode = string.IsNullOrWhiteSpace(Barcode) ? null : Barcode.Trim(),
            NameAr = NameAr.Trim(),
            NameEn = string.IsNullOrWhiteSpace(NameEn) ? null : NameEn.Trim(),
            Slug = Slug.Trim(),
            BrandId = BrandId,
            ShortDescAr = ShortDescAr,
            ShortDescEn = ShortDescEn,
            DescriptionAr = DescriptionAr,
            DescriptionEn = DescriptionEn,
            Specifications = Specifications
                .Select(specification => new ProductSpecification
                {
                    LabelAr = specification.LabelAr.Trim(),
                    ValueAr = specification.ValueAr.Trim(),
                    LabelEn = specification.LabelEn?.Trim(),
                    ValueEn = specification.ValueEn?.Trim()
                })
                .ToList(),
            Price = ProductPricing.Round(Price),
            DiscountType = Discount?.Type,
            DiscountValue = Discount is null ? null : ProductPricing.Round(Discount.Value),
            DiscountStartsAt = Discount?.StartsAt,
            DiscountEndsAt = Discount?.EndsAt,
            StockQty = StockQty,
            LowStockThreshold = LowStockThreshold,
            Status = Status,
            SeoTitle = SeoTitle,
            SeoDescription = SeoDescription,
            Categories = CategoryIds
                .Select(categoryId => new ProductCategory
                {
                    ProductId = id,
                    CategoryId = categoryId,
                    IsPrimary = PrimaryCategoryId == categoryId
                })
                .ToList(),
            Tags = TagIds.Select(tagId => new ProductTag { ProductId = id, TagId = tagId }).ToList()
        };

        product.SalePrice = ProductPricing.ComputeSalePrice(product.Price, product.DiscountType, product.DiscountValue);

        return product;
    }
}
