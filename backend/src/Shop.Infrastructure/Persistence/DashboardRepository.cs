using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Application.Dashboard;
using Shop.Domain.Orders;

namespace Shop.Infrastructure.Persistence;

public sealed class DashboardRepository(ShopDbContext database) : IDashboardRepository
{
    /// <summary>
    /// Revenue means the total of orders that were not cancelled or returned: a cancelled order never earned
    /// anything, and counting it would flatter the day.
    /// </summary>
    private IQueryable<Order> Earning =>
        database.Orders.AsNoTracking().Where(order => order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Returned);

    public async Task<DashboardSummary> SummaryAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var window = to - from;
        var previousFrom = from - window;

        var current = await Earning.Where(order => order.CreatedAt >= from && order.CreatedAt < to)
            .GroupBy(_ => 1)
            .Select(group => new { Count = group.Count(), Revenue = group.Sum(order => order.Total) })
            .FirstOrDefaultAsync(cancellationToken);

        var previous = await Earning.Where(order => order.CreatedAt >= previousFrom && order.CreatedAt < from)
            .GroupBy(_ => 1)
            .Select(group => new { Count = group.Count(), Revenue = group.Sum(order => order.Total) })
            .FirstOrDefaultAsync(cancellationToken);

        var pending = await database.Orders.CountAsync(
            order => order.Status == OrderStatus.New || order.Status == OrderStatus.Confirmed || order.Status == OrderStatus.Processing,
            cancellationToken);

        var lowStock = await database.Products.CountAsync(
            product => !product.IsDeleted && product.Status == Shop.Domain.Catalog.ProductStatus.Published && product.StockQty <= product.LowStockThreshold,
            cancellationToken);

        var orders = current?.Count ?? 0;
        var revenue = current?.Revenue ?? 0m;

        return new DashboardSummary(
            orders,
            revenue,
            Percent(orders, previous?.Count ?? 0),
            Percent(revenue, previous?.Revenue ?? 0m),
            pending,
            lowStock,
            orders == 0 ? 0m : Math.Round(revenue / orders, 2));
    }

    /// <summary>A change against a period with no orders is not a percentage; it is nothing.</summary>
    private static int? Percent(int current, int previous) =>
        previous == 0 ? null : (int)Math.Round((current - previous) * 100m / previous);

    private static decimal? Percent(decimal current, decimal previous) =>
        previous == 0 ? null : Math.Round((current - previous) * 100m / previous, 1);

    public async Task<IReadOnlyList<SalesPoint>> SalesAsync(DateTimeOffset from, DateTimeOffset to, TimeSpan shopOffset, int days, CancellationToken cancellationToken)
    {
        var rows = await Earning
            .Where(order => order.CreatedAt >= from && order.CreatedAt < to)
            .Select(order => new { order.CreatedAt, order.Total })
            .ToListAsync(cancellationToken);

        // Grouped here rather than in SQL so the buckets are the shop's own days, not the database's timezone.
        var byDay = rows
            .GroupBy(order => order.CreatedAt.ToOffset(shopOffset).Date)
            .ToDictionary(group => group.Key, group => group.Sum(order => order.Total));

        var points = new List<SalesPoint>();
        var firstDay = from.ToOffset(shopOffset).Date;

        for (var index = 0; index < days; index++)
        {
            var day = firstDay.AddDays(index);

            // A day with no sales is a zero, not a gap: a chart that skips quiet days lies about the shape.
            points.Add(new SalesPoint($"{day.Day:00}/{day.Month:00}", byDay.TryGetValue(day, out var value) ? value : 0m));
        }

        return points;
    }

    public async Task<IReadOnlyList<StatusSlice>> OrderStatusAsync(CancellationToken cancellationToken)
    {
        var rows = await database.Orders.AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new StatusSlice(row.Status switch
            {
                OrderStatus.OutForDelivery => "out_for_delivery",
                _ => row.Status.ToString().ToLowerInvariant()
            }, row.Count))
            .OrderByDescending(slice => slice.Count)
            .ToList();
    }

    public async Task<IReadOnlyList<TopProduct>> TopProductsAsync(DateTimeOffset from, int take, CancellationToken cancellationToken)
    {
        // A join rather than a subquery: the grouping needs the order's date and status, and EF cannot carry
        // an Any() through a GroupBy into SQL.
        var rows = await database.Set<OrderItem>().AsNoTracking()
            .Join(
                database.Orders.AsNoTracking().Where(order => order.CreatedAt >= from
                    && order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Returned),
                item => item.OrderId,
                order => order.Id,
                (item, order) => new { item.NameAr, item.Quantity, item.LineTotal })
            .GroupBy(row => row.NameAr)
            .Select(group => new { NameAr = group.Key, Quantity = group.Sum(row => row.Quantity), Revenue = group.Sum(row => row.LineTotal) })
            .OrderByDescending(product => product.Quantity)
            .Take(take)
            .ToListAsync(cancellationToken);

        return rows.Select(row => new TopProduct(row.NameAr, row.Quantity, row.Revenue)).ToList();
    }

    public async Task<IReadOnlyList<RecentOrder>> RecentOrdersAsync(int take, CancellationToken cancellationToken) =>
        await database.Orders.AsNoTracking()
            .OrderByDescending(order => order.CreatedAt)
            .Take(take)
            .Select(order => new RecentOrder(order.OrderNumber, order.CustomerName, order.Status.ToString().ToLowerInvariant(), order.Total, order.CreatedAt))
            .ToListAsync(cancellationToken);

    public Task<int> PendingOlderThanAsync(TimeSpan age, CancellationToken cancellationToken)
    {
        var cutoff = DateTimeOffset.UtcNow - age;

        return database.Orders.CountAsync(order => order.Status == OrderStatus.New && order.CreatedAt < cutoff, cancellationToken);
    }
}
