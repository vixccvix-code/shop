using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class UpdateProductCommandHandler(IProductRepository products)
    : IRequestHandler<UpdateProductCommand, UpdateProductResult>
{
    public async Task<UpdateProductResult> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.Id, cancellationToken);

        if (product is null)
        {
            return UpdateProductResult.Rejected("product.not_found");
        }

        var input = request.Product;

        if (await products.SkuExistsAsync(input.Sku.Trim(), request.Id, cancellationToken))
        {
            return UpdateProductResult.Rejected("product.sku_taken", nameof(input.Sku));
        }

        if (await products.SlugExistsAsync(input.Slug.Trim(), request.Id, cancellationToken))
        {
            return UpdateProductResult.Rejected("product.slug_taken", nameof(input.Slug));
        }

        input.ApplyTo(product);

        await products.SaveChangesAsync(cancellationToken);

        return UpdateProductResult.Updated(product.Id);
    }
}
