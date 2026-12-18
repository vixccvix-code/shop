using Shop.Application.Inventory;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;

namespace Shop.Application.Common.Interfaces;

public interface IInventoryRepository
{
    Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(InventoryListQuery query, CancellationToken cancellationToken);

    Task<Product?> FindAsync(Guid productId, CancellationToken cancellationToken);

    Task<IReadOnlyList<StockMovement>> MovementsAsync(Guid productId, CancellationToken cancellationToken);

    Task AddMovementAsync(StockMovement movement, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
