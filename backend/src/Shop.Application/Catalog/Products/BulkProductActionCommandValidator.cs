using FluentValidation;

namespace Shop.Application.Catalog.Products;

public sealed class BulkProductActionCommandValidator : AbstractValidator<BulkProductActionCommand>
{
    public BulkProductActionCommandValidator()
    {
        RuleFor(x => x.Ids).NotEmpty();
        RuleFor(x => x.Action).Must(BulkProductActions.All.Contains)
            .WithMessage($"Action must be one of: {string.Join(", ", BulkProductActions.All)}.");
        RuleFor(x => x.PricePercent).NotNull().When(x => x.Action == BulkProductActions.PricePercent);
        RuleFor(x => x.PricePercent)
            .Must(percent => percent is > -100m and <= 1000m)
            .When(x => x.PricePercent is not null)
            .WithMessage("A percentage change must be above -100 and at most 1000.");
        RuleFor(x => x.CategoryId).NotNull().When(x => x.Action == BulkProductActions.MoveCategory);
    }
}
