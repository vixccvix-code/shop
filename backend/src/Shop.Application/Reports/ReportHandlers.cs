using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Reports;

public sealed class SalesReportQueryHandler(IReportsRepository reports) : IRequestHandler<SalesReportQuery, IReadOnlyList<SalesReportRow>>
{
    public Task<IReadOnlyList<SalesReportRow>> Handle(SalesReportQuery request, CancellationToken cancellationToken) =>
        reports.SalesAsync(new ReportRange(request.From, request.To), cancellationToken);
}

public sealed class ProductsReportQueryHandler(IReportsRepository reports) : IRequestHandler<ProductsReportQuery, IReadOnlyList<ProductReportRow>>
{
    public Task<IReadOnlyList<ProductReportRow>> Handle(ProductsReportQuery request, CancellationToken cancellationToken) =>
        reports.ProductsAsync(new ReportRange(request.From, request.To), cancellationToken);
}

public sealed class InventoryReportQueryHandler(IReportsRepository reports) : IRequestHandler<InventoryReportQuery, IReadOnlyList<InventoryReportRow>>
{
    public Task<IReadOnlyList<InventoryReportRow>> Handle(InventoryReportQuery request, CancellationToken cancellationToken) =>
        reports.InventoryAsync(cancellationToken);
}
