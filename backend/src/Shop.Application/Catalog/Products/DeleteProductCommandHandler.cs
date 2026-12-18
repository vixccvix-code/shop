using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class DeleteProductCommandHandler(IProductRepository products)
    : IRequestHandler<DeleteProductCommand, bool>
{
    public async Task<bool> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.Id, cancellationToken);

        if (product is null)
        {
            return false;
        }

        product.IsDeleted = true;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await products.SaveChangesAsync(cancellationToken);

        return true;
    }
}
