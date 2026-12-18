using MediatR;

namespace Shop.Application.Dashboard;

public sealed record DashboardSummary(
    int TodayOrders,
    decimal TodayRevenue,
    int? OrdersChangePercent,
    decimal? RevenueChangePercent,
    int PendingOrders,
    int LowStockProducts,
    decimal AverageOrderValue);

public sealed record SalesPoint(string Label, decimal Value);

public sealed record StatusSlice(string Status, int Count);

public sealed record TopProduct(string NameAr, int Quantity, decimal Revenue);

public sealed record RecentOrder(string OrderNumber, string CustomerName, string Status, decimal Total, DateTimeOffset CreatedAt);

public sealed record Insight(string Code, string Title, string? Detail, string Tone);

public sealed record DashboardSummaryQuery : IRequest<DashboardSummary>;

public sealed record DashboardSalesQuery(string Range) : IRequest<IReadOnlyList<SalesPoint>>;

public sealed record DashboardOrderStatusQuery : IRequest<IReadOnlyList<StatusSlice>>;

public sealed record DashboardTopProductsQuery : IRequest<IReadOnlyList<TopProduct>>;

public sealed record DashboardRecentOrdersQuery : IRequest<IReadOnlyList<RecentOrder>>;

public sealed record DashboardInsightsQuery : IRequest<IReadOnlyList<Insight>>;
