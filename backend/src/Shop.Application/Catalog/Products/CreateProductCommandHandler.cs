using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class CreateProductCommandHandler(IProductRepository products)
    : IRequestHandler<CreateProductCommand, CreateProductResult>
{
    public async Task<CreateProductResult> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var input = request.Product;

        if (await products.SkuExistsAsync(input.Sku.Trim(), null, cancellationToken))
        {
            return CreateProductResult.Rejected("product.sku_taken", nameof(input.Sku));
        }

        if (await products.SlugExistsAsync(input.Slug.Trim(), null, cancellationToken))
        {
            return CreateProductResult.Rejected("product.slug_taken", nameof(input.Slug));
        }

        var brandName = input.BrandId is null
            ? null
            : await products.BrandNameAsync(input.BrandId.Value, cancellationToken);

        var product = input.ToEntity(Guid.NewGuid(), brandName);

        await products.AddAsync(product, cancellationToken);
        await products.SaveChangesAsync(cancellationToken);

        return CreateProductResult.Created(product.Id);
    }
}
