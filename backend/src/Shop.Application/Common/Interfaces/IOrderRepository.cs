using Shop.Domain.Orders;

namespace Shop.Application.Common.Interfaces;

public interface IOrderRepository
{
    Task<IDbTransactionScope> BeginTransactionAsync(CancellationToken cancellationToken);

    Task AddAsync(Order order, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task<Order?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<Order?> FindByNumberAsync(string orderNumber, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> SearchAsync(string? status, string? query, DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize, CancellationToken cancellationToken);
}

/// <summary>The transaction boundary, so the handler owns it without depending on EF Core directly.</summary>
public interface IDbTransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);

    Task RollbackAsync(CancellationToken cancellationToken);
}

/// <summary>07's order_number_seq, formatted the way the table comment shows: ORD-2026-000123.</summary>
public interface IOrderNumberGenerator
{
    Task<string> NextAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
