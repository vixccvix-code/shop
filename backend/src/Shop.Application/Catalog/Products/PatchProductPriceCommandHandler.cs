using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

public sealed class PatchProductPriceCommandHandler(IProductRepository products)
    : IRequestHandler<PatchProductPriceCommand, bool>
{
    public async Task<bool> Handle(PatchProductPriceCommand request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.Id, cancellationToken);

        if (product is null)
        {
            return false;
        }

        product.Price = ProductPricing.Round(request.Price);
        product.DiscountType = request.Discount?.Type;
        product.DiscountValue = request.Discount is null ? null : ProductPricing.Round(request.Discount.Value);
        product.DiscountStartsAt = request.Discount?.StartsAt;
        product.DiscountEndsAt = request.Discount?.EndsAt;
        product.SalePrice = ProductPricing.ComputeSalePrice(product.Price, product.DiscountType, product.DiscountValue);
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await products.SaveChangesAsync(cancellationToken);

        return true;
    }
}
