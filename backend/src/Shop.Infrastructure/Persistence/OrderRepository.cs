using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Orders;

namespace Shop.Infrastructure.Persistence;

public sealed class OrderRepository(ShopDbContext database) : IOrderRepository
{
    public async Task<IDbTransactionScope> BeginTransactionAsync(CancellationToken cancellationToken) =>
        new TransactionScope(await database.Database.BeginTransactionAsync(cancellationToken));

    public async Task AddAsync(Order order, CancellationToken cancellationToken) =>
        await database.Orders.AddAsync(order, cancellationToken);

    public async Task AddHistoryAsync(OrderStatusHistory entry, CancellationToken cancellationToken) =>
        await database.OrderStatusHistory.AddAsync(entry, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);

    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Orders.Include(order => order.Items).Include(order => order.History)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> FindByNumberAsync(string orderNumber, CancellationToken cancellationToken) =>
        database.Orders.Include(order => order.Items).Include(order => order.History)
            .FirstOrDefaultAsync(order => order.OrderNumber == orderNumber, cancellationToken);

    public async Task<IReadOnlyList<Order>> ByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await database.Orders.AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Order>> SearchAsync(
        string? status,
        string? query,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var orders = database.Orders.AsNoTracking().Include(order => order.Items).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OrderStatus>(status.Replace("_", string.Empty), ignoreCase: true, out var parsed))
        {
            orders = orders.Where(order => order.Status == parsed);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            orders = orders.Where(order => order.OrderNumber.Contains(term) || order.CustomerPhone.Contains(term) || order.CustomerName.Contains(term));
        }

        if (from is { } start)
        {
            orders = orders.Where(order => order.CreatedAt >= start);
        }

        if (to is { } end)
        {
            orders = orders.Where(order => order.CreatedAt <= end);
        }

        return await orders
            .OrderByDescending(order => order.CreatedAt)
            .Skip((Math.Max(page, 1) - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    private sealed class TransactionScope(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction) : IDbTransactionScope
    {
        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken) => transaction.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}

/// <summary>07: CREATE SEQUENCE order_number_seq, rendered as ORD-YYYY-NNNNNN.</summary>
public sealed class OrderNumberGenerator(ShopDbContext database) : IOrderNumberGenerator
{
    public async Task<string> NextAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var value = await database.Database
            .SqlQuery<long>($"select nextval('order_number_seq') as \"Value\"")
            .FirstAsync(cancellationToken);

        return $"ORD-{now.Year}-{value:D6}";
    }
}
