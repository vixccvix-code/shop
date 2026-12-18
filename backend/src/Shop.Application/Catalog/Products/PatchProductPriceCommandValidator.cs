using FluentValidation;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

public sealed class PatchProductPriceCommandValidator : AbstractValidator<PatchProductPriceCommand>
{
    public PatchProductPriceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m);

        When(x => x.Discount is not null, () =>
        {
            RuleFor(x => x.Discount!.Value).GreaterThan(0m);

            When(x => x.Discount!.Type == DiscountType.Percent, () =>
                RuleFor(x => x.Discount!.Value).LessThanOrEqualTo(ProductPricing.MaxPercent));

            When(x => x.Discount!.Type == DiscountType.Fixed, () =>
                RuleFor(x => x.Discount!.Value)
                    .Must((command, value) => value <= command.Price)
                    .WithMessage("A fixed discount cannot be larger than the price."));
        });
    }
}
