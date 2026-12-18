namespace Shop.Application.Catalog.Products.Import;

/// <summary>
/// One row of an import file. 02 §US-A9 says the import adds products and updates prices and stock in
/// bulk, so those are the fields it carries; the rest of a product is edited in the form.
/// </summary>
public sealed record ProductImportRow(
    int Line,
    string Sku,
    string? NameAr,
    string? NameEn,
    string? Slug,
    decimal? Price,
    string? DiscountType,
    decimal? DiscountValue,
    int? StockQty,
    int? LowStockThreshold,
    string? Status);

public sealed record ProductImportError(int Line, string Message);

public enum ProductImportStatus
{
    Queued,
    Running,
    Completed,
    Failed
}

/// <summary>The state 08's GET /admin/products/import/{jobId} reports.</summary>
public sealed record ProductImportJob(
    Guid Id,
    ProductImportStatus Status,
    int Total,
    int Created,
    int Updated,
    IReadOnlyList<ProductImportError> Errors,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);
