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

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);

    public Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Orders.Include(order => order.Items).Include(order => order.History)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> FindByNumberAsync(string orderNumber, CancellationToken cancellationToken) =>
        database.Orders.Include(order => order.Items).Include(order => order.History)
            .FirstOrDefaultAsync(order => order.OrderNumber == orderNumber, cancellationToken);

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
