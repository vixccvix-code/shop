using FluentValidation;

namespace Shop.Application.Catalog.Products;

public sealed class GetProductQueryValidator : AbstractValidator<GetProductQuery>
{
    public GetProductQueryValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
