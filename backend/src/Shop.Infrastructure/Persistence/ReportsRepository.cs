using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Application.Reports;
using Shop.Domain.Orders;
using Shop.Infrastructure.Persistence;

namespace Shop.Application.Reports;

public sealed class ReportsRepository(ShopDbContext database) : IReportsRepository
{
    /// <summary>The same definition of revenue the dashboard uses: cancelled and returned orders earned nothing.</summary>
    private IQueryable<Order> Earning =>
        database.Orders.AsNoTracking().Where(order => order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Returned);

    public async Task<IReadOnlyList<SalesReportRow>> SalesAsync(ReportRange range, CancellationToken cancellationToken)
    {
        var rows = await Earning
            .Where(order => order.CreatedAt >= range.From && order.CreatedAt < range.To)
            .Select(order => new { order.CreatedAt, order.Total, order.DiscountTotal, order.ShippingFee })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.CreatedAt.Date)
            .OrderBy(group => group.Key)
            .Select(group => new SalesReportRow(
                new DateTimeOffset(group.Key, TimeSpan.Zero),
                group.Count(),
                group.Sum(row => row.Total),
                group.Sum(row => row.DiscountTotal),
                group.Sum(row => row.ShippingFee)))
            .ToList();
    }

    public async Task<IReadOnlyList<ProductReportRow>> ProductsAsync(ReportRange range, CancellationToken cancellationToken)
    {
        var sold = await database.Set<OrderItem>().AsNoTracking()
            .Join(
                Earning.Where(order => order.CreatedAt >= range.From && order.CreatedAt < range.To),
                item => item.OrderId,
                order => order.Id,
                (item, order) => item)
            .GroupBy(item => new { item.ProductId, item.Sku, item.NameAr })
            .Select(group => new { group.Key.ProductId, group.Key.Sku, group.Key.NameAr, Sold = group.Sum(item => item.Quantity), Revenue = group.Sum(item => item.LineTotal) })
            .ToListAsync(cancellationToken);

        var stocks = await database.Products.AsNoTracking()
            .Select(product => new { product.Id, product.StockQty })
            .ToDictionaryAsync(product => product.Id, product => product.StockQty, cancellationToken);

        return sold
            .Select(row => new ProductReportRow(row.Sku, row.NameAr, row.Sold, row.Revenue, stocks.TryGetValue(row.ProductId, out var stock) ? stock : 0))
            .OrderByDescending(row => row.Revenue)
            .ToList();
    }

    public async Task<IReadOnlyList<InventoryReportRow>> InventoryAsync(CancellationToken cancellationToken)
    {
        var rows = await database.Products.AsNoTracking()
            .Where(product => !product.IsDeleted)
            .Select(product => new { product.Sku, product.NameAr, product.StockQty, product.LowStockThreshold, product.SalePrice })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new InventoryReportRow(row.Sku, row.NameAr, row.StockQty, row.LowStockThreshold, row.StockQty * row.SalePrice))
            .OrderBy(row => row.StockQty)
            .ToList();
    }
}
