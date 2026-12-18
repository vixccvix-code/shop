using FluentValidation;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// T102: the discount rules the schema cannot express. 07-data-model.sql pins price, discount_value
/// and sale_price at >= 0; the rest follows from that arithmetic (a percent over 100, or a fixed
/// discount above the price, would push the sale price below zero).
/// </summary>
public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Product).NotNull();

        When(x => x.Product is not null, () =>
        {
            RuleFor(x => x.Product.Sku).NotEmpty().MaximumLength(60);
            RuleFor(x => x.Product.Barcode).MaximumLength(60);
            RuleFor(x => x.Product.NameAr).NotEmpty().MaximumLength(250);
            RuleFor(x => x.Product.NameEn).MaximumLength(250);
            RuleFor(x => x.Product.Slug).NotEmpty().MaximumLength(280)
                .Matches("^[a-z0-9]+(-[a-z0-9]+)*$").WithMessage("The slug may only contain lowercase letters, digits and single hyphens.");
            RuleFor(x => x.Product.ShortDescAr).MaximumLength(500);
            RuleFor(x => x.Product.ShortDescEn).MaximumLength(500);
            RuleFor(x => x.Product.Price).GreaterThanOrEqualTo(0m);
            RuleFor(x => x.Product.StockQty).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Product.LowStockThreshold).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Product.SeoTitle).MaximumLength(200);
            RuleFor(x => x.Product.SeoDescription).MaximumLength(400);

            RuleFor(x => x.Product.CategoryIds).NotEmpty();
            RuleFor(x => x.Product.PrimaryCategoryId)
                .Must((command, primary) => primary is null || command.Product.CategoryIds.Contains(primary.Value))
                .WithMessage("The primary category must be one of the product's categories.");

            RuleForEach(x => x.Product.Specifications).ChildRules(specification =>
            {
                specification.RuleFor(s => s.LabelAr).NotEmpty();
                specification.RuleFor(s => s.ValueAr).NotEmpty();
            });

            When(x => x.Product.Discount is not null, () =>
            {
                RuleFor(x => x.Product.Discount!.Value).GreaterThan(0m);

                When(x => x.Product.Discount!.Type == DiscountType.Percent, () =>
                {
                    RuleFor(x => x.Product.Discount!.Value)
                        .LessThanOrEqualTo(ProductPricing.MaxPercent)
                        .WithMessage("A percentage discount cannot exceed 100.");
                });

                When(x => x.Product.Discount!.Type == DiscountType.Fixed, () =>
                {
                    RuleFor(x => x.Product.Discount!.Value)
                        .Must((command, value) => value <= command.Product.Price)
                        .WithMessage("A fixed discount cannot be larger than the price.");
                });

                When(x => x.Product.Discount!.StartsAt is not null && x.Product.Discount!.EndsAt is not null, () =>
                {
                    RuleFor(x => x.Product.Discount!.EndsAt)
                        .Must((command, endsAt) => endsAt >= command.Product.Discount!.StartsAt)
                        .WithMessage("The discount cannot end before it starts.");
                });
            });
        });
    }
}
