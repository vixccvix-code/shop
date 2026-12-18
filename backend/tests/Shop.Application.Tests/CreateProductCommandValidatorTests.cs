using Shop.Application.Catalog.Products;
using Shop.Domain.Catalog;

namespace Shop.Application.Tests;

public sealed class CreateProductCommandValidatorTests
{
    private static CreateProductCommand Command(ProductInput input) => new(input);

    private static ProductInput ValidInput(
        decimal price = 69.00m,
        ProductDiscountInput? discount = null,
        IReadOnlyList<Guid>? categoryIds = null,
        Guid? primaryCategoryId = null,
        DateTimeOffset? startsAt = null,
        DateTimeOffset? endsAt = null) =>
        new(
            Sku: "SKU-1",
            Barcode: null,
            NameAr: "تي شيرت",
            NameEn: "T-shirt",
            Slug: "t-shirt",
            BrandId: null,
            ShortDescAr: null,
            ShortDescEn: null,
            DescriptionAr: null,
            DescriptionEn: null,
            Specifications: [new ProductSpecificationInput("الخامة", "قطن", "Material", "Cotton")],
            Price: price,
            Discount: discount,
            StockQty: 10,
            LowStockThreshold: 2,
            Status: ProductStatus.Draft,
            CategoryIds: categoryIds ?? [Guid.NewGuid()],
            PrimaryCategoryId: primaryCategoryId,
            TagIds: [],
            SeoTitle: null,
            SeoDescription: null);

    [Fact]
    public void A_plain_product_passes()
    {
        Assert.True(new CreateProductCommandValidator().Validate(Command(ValidInput())).IsValid);
    }

    [Fact]
    public void A_percentage_discount_within_bounds_passes()
    {
        var discount = new ProductDiscountInput(DiscountType.Percent, 35m, null, null);
        Assert.True(new CreateProductCommandValidator().Validate(Command(ValidInput(discount: discount))).IsValid);
    }

    [Fact]
    public void A_percentage_above_one_hundred_fails()
    {
        var discount = new ProductDiscountInput(DiscountType.Percent, 120m, null, null);
        var result = new CreateProductCommandValidator().Validate(Command(ValidInput(discount: discount)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("cannot exceed 100"));
    }

    [Fact]
    public void A_fixed_discount_above_the_price_fails()
    {
        var discount = new ProductDiscountInput(DiscountType.Fixed, 80m, null, null);
        var result = new CreateProductCommandValidator().Validate(Command(ValidInput(price: 69m, discount: discount)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("cannot be larger than the price"));
    }

    [Fact]
    public void A_zero_discount_fails()
    {
        var discount = new ProductDiscountInput(DiscountType.Percent, 0m, null, null);
        Assert.False(new CreateProductCommandValidator().Validate(Command(ValidInput(discount: discount))).IsValid);
    }

    [Fact]
    public void A_discount_that_ends_before_it_starts_fails()
    {
        var startsAt = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var endsAt = new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero);
        var discount = new ProductDiscountInput(DiscountType.Percent, 10m, startsAt, endsAt);
        var result = new CreateProductCommandValidator().Validate(Command(ValidInput(discount: discount)));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("cannot end before it starts"));
    }

    [Fact]
    public void A_product_needs_a_category()
    {
        var result = new CreateProductCommandValidator().Validate(Command(ValidInput(categoryIds: [])));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void The_primary_category_must_be_one_of_the_categories()
    {
        var result = new CreateProductCommandValidator()
            .Validate(Command(ValidInput(primaryCategoryId: Guid.NewGuid())));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorMessage.Contains("primary category"));
    }

    [Fact]
    public void The_sale_price_is_computed_when_the_entity_is_built()
    {
        var discount = new ProductDiscountInput(DiscountType.Percent, 35m, null, null);
        var product = ValidInput(discount: discount).ToEntity(Guid.NewGuid());

        Assert.Equal(69.00m, product.Price);
        Assert.Equal(44.85m, product.SalePrice);
    }
}
