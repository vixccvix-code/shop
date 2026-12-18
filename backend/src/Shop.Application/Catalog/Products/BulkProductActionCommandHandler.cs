using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

public sealed class BulkProductActionCommandHandler(IProductRepository products)
    : IRequestHandler<BulkProductActionCommand, BulkProductActionResult>
{
    public async Task<BulkProductActionResult> Handle(BulkProductActionCommand request, CancellationToken cancellationToken)
    {
        var found = new List<Product>();

        foreach (var id in request.Ids.Distinct())
        {
            var product = await products.FindAsync(id, cancellationToken);

            if (product is not null)
            {
                found.Add(product);
            }
        }

        if (found.Count == 0)
        {
            return BulkProductActionResult.Rejected("product.not_found");
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var product in found)
        {
            switch (request.Action)
            {
                case BulkProductActions.Publish:
                    product.Status = ProductStatus.Published;
                    break;

                case BulkProductActions.Unpublish:
                    product.Status = ProductStatus.Draft;
                    break;

                case BulkProductActions.Delete:
                    product.IsDeleted = true;
                    break;

                case BulkProductActions.PricePercent:
                    // The same rounding and sale-price rule as the single edit, applied to each row.
                    product.Price = ProductPricing.Round(product.Price * (1m + request.PricePercent!.Value / 100m));
                    product.SalePrice = ProductPricing.ComputeSalePrice(product.Price, product.DiscountType, product.DiscountValue);
                    break;

                case BulkProductActions.MoveCategory:
                    product.Categories.Clear();
                    product.Categories.Add(new ProductCategory
                    {
                        ProductId = product.Id,
                        CategoryId = request.CategoryId!.Value,
                        IsPrimary = true
                    });
                    break;
            }

            product.UpdatedAt = now;
        }

        await products.SaveChangesAsync(cancellationToken);

        return BulkProductActionResult.Done(found.Count);
    }
}
