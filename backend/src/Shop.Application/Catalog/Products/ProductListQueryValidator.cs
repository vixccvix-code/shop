using FluentValidation;

namespace Shop.Application.Catalog.Products;

public sealed class ProductListQueryValidator : AbstractValidator<ProductListQuery>
{
    public const int MaxPageSize = 100;

    public ProductListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize);
        RuleFor(x => x.Sort).Must(ProductSort.All.Contains)
            .WithMessage($"Sort must be one of: {string.Join(", ", ProductSort.All)}.");
        RuleFor(x => x.MinPrice).GreaterThanOrEqualTo(0m).When(x => x.MinPrice is not null);
        RuleFor(x => x.MaxPrice).GreaterThanOrEqualTo(0m).When(x => x.MaxPrice is not null);
        RuleFor(x => x.MaxPrice)
            .Must((query, max) => query.MinPrice is null || max >= query.MinPrice)
            .When(x => x.MaxPrice is not null && x.MinPrice is not null)
            .WithMessage("maxPrice cannot be smaller than minPrice.");
    }
}
