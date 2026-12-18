using Shop.Domain.Common;

namespace Shop.Domain.Catalog;

public sealed class Product : AuditableEntity
{
    public string Sku { get; set; } = string.Empty;

    public string? Barcode { get; set; }

    public string NameAr { get; set; } = string.Empty;

    public string? NameEn { get; set; }

    public string Slug { get; set; } = string.Empty;

    public Guid? BrandId { get; set; }

    public Brand? Brand { get; set; }

    public string? ShortDescAr { get; set; }

    public string? ShortDescEn { get; set; }

    public string? DescriptionAr { get; set; }

    public string? DescriptionEn { get; set; }

    public List<ProductSpecification> Specifications { get; set; } = [];

    /// <summary>Base price before discount, in EGP (BR-1).</summary>
    public decimal Price { get; set; }

    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }

    /// <summary>Final price after the discount; computed on save (08: "الـ salePrice يحسبه السيرفر").</summary>
    public decimal SalePrice { get; set; }

    public DateTimeOffset? DiscountStartsAt { get; set; }

    public DateTimeOffset? DiscountEndsAt { get; set; }

    /// <summary>Single inventory number per product, no branches (01 §3).</summary>
    public int StockQty { get; set; }

    public int LowStockThreshold { get; set; } = 5;

    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    public bool IsFeatured { get; set; }

    /// <summary>BR-4: incremented on the first delivered transition, decremented on returned.</summary>
    public int SalesCount { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    /// <summary>BR-6: normalize_ar(name_ar || name_en || brand || sku), written on save.</summary>
    public string SearchText { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();

    public ICollection<ProductCategory> Categories { get; set; } = new List<ProductCategory>();

    public ICollection<ProductTag> Tags { get; set; } = new List<ProductTag>();
}
