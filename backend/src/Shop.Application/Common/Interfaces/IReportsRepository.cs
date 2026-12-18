using Shop.Application.Reports;

namespace Shop.Application.Common.Interfaces;

public interface IReportsRepository
{
    Task<IReadOnlyList<SalesReportRow>> SalesAsync(ReportRange range, CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductReportRow>> ProductsAsync(ReportRange range, CancellationToken cancellationToken);

    Task<IReadOnlyList<InventoryReportRow>> InventoryAsync(CancellationToken cancellationToken);
}
