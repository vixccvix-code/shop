using Shop.Application.Dashboard;

namespace Shop.Application.Common.Interfaces;

/// <summary>
/// The dashboard's reads. They are aggregates over the order and product tables, so they live behind this
/// rather than in the handlers: a handler that wrote its own SQL would be the fourth place the definition of
/// "revenue" appears.
/// </summary>
public interface IDashboardRepository
{
    Task<DashboardSummary> SummaryAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);

    /// <summary>
    /// The bounds are UTC because that is what the database stores; the offset is what the shop's own days are
    /// cut on, so the labels and the buckets belong to the shop rather than to the server's clock.
    /// </summary>
    Task<IReadOnlyList<SalesPoint>> SalesAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, TimeSpan shopOffset, int days, CancellationToken cancellationToken);

    Task<IReadOnlyList<StatusSlice>> OrderStatusAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<TopProduct>> TopProductsAsync(DateTimeOffset from, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<RecentOrder>> RecentOrdersAsync(int take, CancellationToken cancellationToken);

    Task<int> PendingOlderThanAsync(TimeSpan age, CancellationToken cancellationToken);
}
