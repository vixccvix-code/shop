using FluentValidation;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// T102: the rules the schema cannot express, shared by create and update. 07-data-model.sql pins
/// price, discount_value and sale_price at >= 0; the rest follows from that arithmetic (a percent
/// over 100, or a fixed discount above the price, would push the sale price below zero).
/// </summary>
public sealed class ProductInputValidator : AbstractValidator<ProductInput>
{
    public ProductInputValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Barcode).MaximumLength(60);
        RuleFor(x => x.NameAr).NotEmpty().MaximumLength(250);
        RuleFor(x => x.NameEn).MaximumLength(250);
        RuleFor(x => x.Slug).NotEmpty().MaximumLength(280)
            .Matches("^[a-z0-9]+(-[a-z0-9]+)*$")
            .WithMessage("The slug may only contain lowercase letters, digits and single hyphens.");
        RuleFor(x => x.ShortDescAr).MaximumLength(500);
        RuleFor(x => x.ShortDescEn).MaximumLength(500);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.StockQty).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LowStockThreshold).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SeoTitle).MaximumLength(200);
        RuleFor(x => x.SeoDescription).MaximumLength(400);

        RuleFor(x => x.CategoryIds).NotEmpty();
        RuleFor(x => x.PrimaryCategoryId)
            .Must((input, primary) => primary is null || input.CategoryIds.Contains(primary.Value))
            .WithMessage("The primary category must be one of the product's categories.");

        RuleForEach(x => x.Specifications).ChildRules(specification =>
        {
            specification.RuleFor(s => s.LabelAr).NotEmpty();
            specification.RuleFor(s => s.ValueAr).NotEmpty();
        });

        When(x => x.Discount is not null, () =>
        {
            RuleFor(x => x.Discount!.Value).GreaterThan(0m);

            When(x => x.Discount!.Type == DiscountType.Percent, () =>
            {
                RuleFor(x => x.Discount!.Value)
                    .LessThanOrEqualTo(ProductPricing.MaxPercent)
                    .WithMessage("A percentage discount cannot exceed 100.");
            });

            When(x => x.Discount!.Type == DiscountType.Fixed, () =>
            {
                RuleFor(x => x.Discount!.Value)
                    .Must((input, value) => value <= input.Price)
                    .WithMessage("A fixed discount cannot be larger than the price.");
            });

            When(x => x.Discount!.StartsAt is not null && x.Discount!.EndsAt is not null, () =>
            {
                RuleFor(x => x.Discount!.EndsAt)
                    .Must((input, endsAt) => endsAt >= input.Discount!.StartsAt)
                    .WithMessage("The discount cannot end before it starts.");
            });
        });
    }
}
