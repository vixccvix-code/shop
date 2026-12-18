using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class GetProductQueryHandler(IProductRepository products)
    : IRequestHandler<GetProductQuery, ProductDetail?>
{
    public async Task<ProductDetail?> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.Id, cancellationToken);

        return product?.ToDetail();
    }
}
