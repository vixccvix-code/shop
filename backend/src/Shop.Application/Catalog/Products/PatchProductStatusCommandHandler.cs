using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class PatchProductStatusCommandHandler(IProductRepository products)
    : IRequestHandler<PatchProductStatusCommand, bool>
{
    public async Task<bool> Handle(PatchProductStatusCommand request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.Id, cancellationToken);

        if (product is null)
        {
            return false;
        }

        product.Status = request.Status;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await products.SaveChangesAsync(cancellationToken);

        return true;
    }
}
