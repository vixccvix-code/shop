using MediatR;
using Shop.Application.Catalog.Products;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Public;

public sealed class PublicProductListHandler(IProductRepository products)
    : IRequestHandler<PublicProductListQuery, PublicProductPage>
{
    public async Task<PublicProductPage> Handle(PublicProductListQuery request, CancellationToken cancellationToken)
    {
        var adminQuery = request.ToAdminQuery();
        var (items, total) = await products.ListAsync(adminQuery, cancellationToken);
        var facets = await products.FacetsAsync(adminQuery, cancellationToken);

        var pageSize = request.PageSize <= 0 ? 24 : request.PageSize;

        return new PublicProductPage(
            items.Select(ToCard).ToList(),
            request.Page,
            pageSize,
            total,
            (int)Math.Ceiling(total / (double)pageSize),
            facets);
    }

    internal static ProductCard ToCard(Product product) => new(
        product.Id,
        product.Slug,
        product.NameAr,
        product.Brand?.NameAr,
        product.Images
            .OrderByDescending(image => image.IsMain)
            .ThenBy(image => image.SortOrder)
            .Select(image => image.ThumbUrl ?? image.Url)
            .FirstOrDefault(),
        product.Price,
        product.SalePrice,
        ProductPricing.ComputeDiscountPercent(product.Price, product.SalePrice),
        product.StockQty <= 0 ? "out" : product.StockQty <= product.LowStockThreshold ? "low" : "in_stock",
        Badges(product));

    /// <summary>08 lists new and best_seller among the card badges.</summary>
    private static List<string> Badges(Product product)
    {
        var badges = new List<string>();

        if (product.CreatedAt > DateTimeOffset.UtcNow.AddDays(-30))
        {
            badges.Add("new");
        }

        if (product.SalesCount >= 20)
        {
            badges.Add("best_seller");
        }

        return badges;
    }
}
