using MediatR;
using Shop.Application.Common;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class ProductListQueryHandler(IProductRepository products)
    : IRequestHandler<ProductListQuery, PagedResult<ProductListItem>>
{
    public async Task<PagedResult<ProductListItem>> Handle(ProductListQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await products.ListAsync(request, cancellationToken);

        return new PagedResult<ProductListItem>(
            items.Select(product => product.ToListItem()).ToList(),
            request.Page,
            request.PageSize,
            total);
    }
}
