using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products.Import;

public sealed class ProcessProductImportCommandHandler(
    IProductImportJobStore jobs,
    IProductRepository products)
    : IRequestHandler<ProcessProductImportCommand, bool>
{
    public async Task<bool> Handle(ProcessProductImportCommand request, CancellationToken cancellationToken)
    {
        var rows = jobs.TakeRows(request.JobId);

        if (rows is null)
        {
            return false;
        }

        jobs.Update(request.JobId, ProductImportStatus.Running, 0, 0, [], null);

        var errors = new List<ProductImportError>();
        var created = 0;
        var updated = 0;
        var now = DateTimeOffset.UtcNow;

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.Sku))
            {
                errors.Add(new ProductImportError(row.Line, "sku is required"));
                continue;
            }

            var existing = await products.FindBySkuAsync(row.Sku.Trim(), cancellationToken);

            if (existing is null)
            {
                if (string.IsNullOrWhiteSpace(row.NameAr) || string.IsNullOrWhiteSpace(row.Slug))
                {
                    errors.Add(new ProductImportError(row.Line, "a new product needs name_ar and slug"));
                    continue;
                }

                var product = new Product
                {
                    Id = Guid.NewGuid(),
                    Sku = row.Sku.Trim(),
                    NameAr = row.NameAr.Trim(),
                    NameEn = string.IsNullOrWhiteSpace(row.NameEn) ? null : row.NameEn.Trim(),
                    Slug = row.Slug.Trim(),
                    Price = ProductPricing.Round(row.Price ?? 0m),
                    StockQty = Math.Max(0, row.StockQty ?? 0),
                    LowStockThreshold = Math.Max(0, row.LowStockThreshold ?? 5),
                    Status = ParseStatus(row.Status),
                    CreatedAt = now,
                    UpdatedAt = now
                };

                ApplyDiscount(product, row);
                product.SalePrice = ProductPricing.ComputeSalePrice(product.Price, product.DiscountType, product.DiscountValue);
                product.SearchText = ProductSearchText.Build(product.NameAr, product.NameEn, null, product.Sku);

                await products.AddAsync(product, cancellationToken);
                created++;
                continue;
            }

            // An existing sku is updated, never re-created: price, discount and stock are what the
            // import is for, and the rest of the product stays as the admin left it.
            if (row.Price is { } price)
            {
                existing.Price = ProductPricing.Round(price);
            }

            if (row.StockQty is { } stock)
            {
                existing.StockQty = Math.Max(0, stock);
            }

            if (row.LowStockThreshold is { } threshold)
            {
                existing.LowStockThreshold = Math.Max(0, threshold);
            }

            if (row.DiscountType is not null || row.DiscountValue is not null)
            {
                ApplyDiscount(existing, row);
            }

            existing.SalePrice = ProductPricing.ComputeSalePrice(existing.Price, existing.DiscountType, existing.DiscountValue);
            existing.UpdatedAt = now;
            updated++;
        }

        await products.SaveChangesAsync(cancellationToken);

        jobs.Update(
            request.JobId,
            errors.Count == 0 ? ProductImportStatus.Completed : ProductImportStatus.Completed,
            created,
            updated,
            errors,
            DateTimeOffset.UtcNow);

        return true;
    }

    private static void ApplyDiscount(Product product, ProductImportRow row)
    {
        var type = row.DiscountType?.Trim().ToLowerInvariant() switch
        {
            "percent" => DiscountType.Percent,
            "fixed" => DiscountType.Fixed,
            _ => (DiscountType?)null
        };

        product.DiscountType = type;
        product.DiscountValue = type is null ? null : row.DiscountValue;
    }

    private static ProductStatus ParseStatus(string? value) =>
        string.Equals(value?.Trim(), "published", StringComparison.OrdinalIgnoreCase)
            ? ProductStatus.Published
            : ProductStatus.Draft;
}
