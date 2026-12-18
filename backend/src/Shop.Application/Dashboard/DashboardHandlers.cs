using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Dashboard;

public sealed class DashboardSummaryQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardSummaryQuery, DashboardSummary>
{
    public Task<DashboardSummary> Handle(DashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;
        var startOfDay = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);

        return dashboard.SummaryAsync(startOfDay.ToUniversalTime(), startOfDay.AddDays(1).ToUniversalTime(), cancellationToken);
    }
}

public sealed class DashboardSalesQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardSalesQuery, IReadOnlyList<SalesPoint>>
{
    public Task<IReadOnlyList<SalesPoint>> Handle(DashboardSalesQuery request, CancellationToken cancellationToken)
    {
        var days = request.Range switch
        {
            "30d" => 30,
            "90d" => 90,
            _ => 7
        };

        var now = DateTimeOffset.Now;
        var startOfDay = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);

        // Inclusive of today, so "7 days" is seven points and not eight.
        return dashboard.SalesAsync(startOfDay.AddDays(-(days - 1)).ToUniversalTime(), startOfDay.AddDays(1).ToUniversalTime(), now.Offset, days, cancellationToken);
    }
}

public sealed class DashboardOrderStatusQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardOrderStatusQuery, IReadOnlyList<StatusSlice>>
{
    public Task<IReadOnlyList<StatusSlice>> Handle(DashboardOrderStatusQuery request, CancellationToken cancellationToken) =>
        dashboard.OrderStatusAsync(cancellationToken);
}

public sealed class DashboardTopProductsQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardTopProductsQuery, IReadOnlyList<TopProduct>>
{
    public Task<IReadOnlyList<TopProduct>> Handle(DashboardTopProductsQuery request, CancellationToken cancellationToken) =>
        dashboard.TopProductsAsync(DateTimeOffset.UtcNow.AddDays(-30), 5, cancellationToken);
}

public sealed class DashboardRecentOrdersQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardRecentOrdersQuery, IReadOnlyList<RecentOrder>>
{
    public Task<IReadOnlyList<RecentOrder>> Handle(DashboardRecentOrdersQuery request, CancellationToken cancellationToken) =>
        dashboard.RecentOrdersAsync(8, cancellationToken);
}

/// <summary>
/// The insights are derived, not stored: each one is a fact about the shop right now with the number that
/// makes it worth reading. They are computed here so the screen has nothing to decide.
/// </summary>
public sealed class DashboardInsightsQueryHandler(IDashboardRepository dashboard)
    : IRequestHandler<DashboardInsightsQuery, IReadOnlyList<Insight>>
{
    public async Task<IReadOnlyList<Insight>> Handle(DashboardInsightsQuery request, CancellationToken cancellationToken)
    {
        var summary = await new DashboardSummaryQueryHandler(dashboard).Handle(new DashboardSummaryQuery(), cancellationToken);
        var stale = await dashboard.PendingOlderThanAsync(TimeSpan.FromHours(24), cancellationToken);
        var insights = new List<Insight>();

        if (stale > 0)
        {
            insights.Add(new Insight(
                "orders.stale",
                $"{stale} طلب جديد لم يتأكد منذ أكثر من يوم",
                "الطلبات الجديدة محتاجة تأكيد بالتكلم مع العميل.",
                "warning"));
        }

        if (summary.LowStockProducts > 0)
        {
            insights.Add(new Insight(
                "stock.low",
                $"{summary.LowStockProducts} منتج قارب على النفاد",
                "المخزون عند الحد الأدنى أو أقل.",
                "warning"));
        }

        if (summary.RevenueChangePercent is { } change && Math.Abs(change) >= 20)
        {
            insights.Add(new Insight(
                "revenue.change",
                change > 0 ? $"إيراد اليوم أعلى بنسبة {change}% من أمس" : $"إيراد اليوم أقل بنسبة {Math.Abs(change)}% من أمس",
                summary.TodayOrders > 0 ? $"من {summary.TodayOrders} طلب اليوم." : null,
                change > 0 ? "success" : "danger"));
        }

        if (insights.Count == 0)
        {
            insights.Add(new Insight("all.quiet", "كل حاجة ماشية طبيعي", "مفيش حاجة محتاجة انتباه دلوقتي.", "success"));
        }

        return insights;
    }
}
