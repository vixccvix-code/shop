using FluentValidation;

namespace Shop.Application.Catalog.Products;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Product).NotNull().SetValidator(new ProductInputValidator());
    }
}
