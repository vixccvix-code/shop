using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Application.Inventory;
using Shop.Domain.Catalog;
using Shop.Domain.Inventory;
using Shop.Domain.Common;

namespace Shop.Infrastructure.Persistence;

public sealed class InventoryRepository(ShopDbContext database) : IInventoryRepository
{
    public async Task<(IReadOnlyList<Product> Items, int Total)> ListAsync(
        InventoryListQuery query,
        CancellationToken cancellationToken)
    {
        var products = database.Products.AsNoTracking().Where(product => !product.IsDeleted);

        if (query.LowStockOnly)
        {
            products = products.Where(product => product.StockQty <= product.LowStockThreshold);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var normalized = ArabicNormalizer.Normalize(query.Q.Trim());

            if (normalized.Length > 0)
            {
                products = products.Where(product => product.SearchText.Contains(normalized));
            }
        }

        var total = await products.CountAsync(cancellationToken);

        var items = await products
            .OrderBy(product => product.StockQty)
            .ThenBy(product => product.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<Product?> FindAsync(Guid productId, CancellationToken cancellationToken) =>
        database.Products.FirstOrDefaultAsync(product => product.Id == productId && !product.IsDeleted, cancellationToken);

    public async Task<IReadOnlyList<StockMovement>> MovementsAsync(Guid productId, CancellationToken cancellationToken) =>
        await database.StockMovements
            .AsNoTracking()
            .Where(movement => movement.ProductId == productId)
            .OrderByDescending(movement => movement.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task AddMovementAsync(StockMovement movement, CancellationToken cancellationToken)
    {
        database.StockMovements.Add(movement);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);
}
