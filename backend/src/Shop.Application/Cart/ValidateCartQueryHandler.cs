using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Cart;

public sealed class ValidateCartQueryHandler(IProductRepository products)
    : IRequestHandler<ValidateCartQuery, CartView>
{
    public async Task<CartView> Handle(ValidateCartQuery request, CancellationToken cancellationToken)
    {
        var lines = new List<CartLineView>();
        var removed = new List<Guid>();
        var subtotal = 0m;
        var discountTotal = 0m;

        foreach (var input in request.Lines.Where(line => line.Qty > 0))
        {
            var product = await products.FindAsync(input.ProductId, cancellationToken);

            // A product that has been deleted or unpublished since it was added cannot be bought.
            if (product is null || product.IsDeleted || product.Status != ProductStatus.Published)
            {
                removed.Add(input.ProductId);
                continue;
            }

            var qty = Math.Min(input.Qty, Math.Max(product.StockQty, 0));
            var inStock = qty > 0;
            var lineTotal = product.SalePrice * qty;

            subtotal += product.Price * qty;
            discountTotal += (product.Price - product.SalePrice) * qty;

            lines.Add(new CartLineView(
                product.Id,
                product.Slug,
                product.NameAr,
                product.Images.OrderByDescending(image => image.IsMain).Select(image => image.ThumbUrl ?? image.Url).FirstOrDefault(),
                qty,
                product.Price,
                product.SalePrice,
                lineTotal,
                product.StockQty,
                inStock,
                inStock ? (qty < input.Qty ? "cart.qty_reduced_to_stock" : null) : "cart.out_of_stock"));
        }

        return new CartView(lines, subtotal, discountTotal, lines.Sum(line => line.Qty), removed);
    }
}
