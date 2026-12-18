using FluentValidation;

namespace Shop.Application.Catalog.Products;

public sealed class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Product).NotNull().SetValidator(new ProductInputValidator());
    }
}
