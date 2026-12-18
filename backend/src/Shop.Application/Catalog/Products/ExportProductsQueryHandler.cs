using System.Globalization;
using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

/// <summary>Every product in the shape the spreadsheet columns describe, in the order they were added.</summary>
public sealed class ExportProductsQueryHandler(IProductRepository products)
    : IRequestHandler<ExportProductsQuery, IReadOnlyList<ProductSpreadsheet.Row>>
{
    public async Task<IReadOnlyList<ProductSpreadsheet.Row>> Handle(ExportProductsQuery request, CancellationToken cancellationToken)
    {
        var all = await products.ListAsync(
            new ProductListQuery(Page: 1, PageSize: ProductListQueryValidator.MaxPageSize, Sort: ProductSort.Newest),
            cancellationToken);

        var rows = new List<ProductSpreadsheet.Row>();

        foreach (var item in all.Items)
        {
            var product = await products.FindAsync(item.Id, cancellationToken);

            if (product is null)
            {
                continue;
            }

            rows.Add(new ProductSpreadsheet.Row(
            [
                product.Sku,
                product.NameAr,
                product.NameEn ?? string.Empty,
                product.Slug,
                product.Barcode ?? string.Empty,
                product.Price.ToString(CultureInfo.InvariantCulture),
                product.DiscountType?.ToString().ToLowerInvariant() ?? string.Empty,
                product.DiscountValue?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                product.StockQty.ToString(CultureInfo.InvariantCulture),
                product.LowStockThreshold.ToString(CultureInfo.InvariantCulture),
                product.Status.ToString().ToLowerInvariant(),
                string.Join('|', product.Categories.Select(link => link.CategoryId)),
                string.Join('|', product.Tags.Select(link => link.TagId))
            ]));
        }

        return rows;
    }
}
