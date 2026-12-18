using MediatR;

namespace Shop.Application.Reports;

/// <summary>One row of the sales report: a day and what it earned.</summary>
public sealed record SalesReportRow(DateTimeOffset Day, int Orders, decimal Revenue, decimal Discounts, decimal Shipping);

public sealed record ProductReportRow(string Sku, string NameAr, int Sold, decimal Revenue, int StockQty);

public sealed record InventoryReportRow(string Sku, string NameAr, int StockQty, int LowStockThreshold, decimal StockValue);

public sealed record ReportRange(DateTimeOffset From, DateTimeOffset To);

public sealed record SalesReportQuery(DateTimeOffset From, DateTimeOffset To) : IRequest<IReadOnlyList<SalesReportRow>>;

public sealed record ProductsReportQuery(DateTimeOffset From, DateTimeOffset To) : IRequest<IReadOnlyList<ProductReportRow>>;

public sealed record InventoryReportQuery : IRequest<IReadOnlyList<InventoryReportRow>>;
