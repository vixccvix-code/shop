using MediatR;
using Shop.Application.Common;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Inventory;

namespace Shop.Application.Inventory;

public sealed class InventoryListQueryHandler(IInventoryRepository inventory)
    : IRequestHandler<InventoryListQuery, PagedResult<InventoryItem>>
{
    public async Task<PagedResult<InventoryItem>> Handle(InventoryListQuery request, CancellationToken cancellationToken)
    {
        var (items, total) = await inventory.ListAsync(request, cancellationToken);

        return new PagedResult<InventoryItem>(
            items.Select(product => new InventoryItem(
                product.Id,
                product.Sku,
                product.NameAr,
                product.StockQty,
                product.LowStockThreshold,
                product.StockQty <= product.LowStockThreshold,
                product.Status)).ToList(),
            request.Page,
            request.PageSize,
            total);
    }
}

public sealed class StockMovementsQueryHandler(IInventoryRepository inventory)
    : IRequestHandler<StockMovementsQuery, IReadOnlyList<StockMovementItem>>
{
    public async Task<IReadOnlyList<StockMovementItem>> Handle(StockMovementsQuery request, CancellationToken cancellationToken)
    {
        var movements = await inventory.MovementsAsync(request.ProductId, cancellationToken);

        return movements
            .Select(movement => new StockMovementItem(
                movement.Id,
                movement.Delta,
                movement.QtyAfter,
                movement.Reason,
                movement.Note,
                movement.CreatedBy,
                movement.CreatedAt))
            .ToList();
    }
}

public sealed class AdjustStockCommandHandler(IInventoryRepository inventory, ICurrentUser currentUser)
    : IRequestHandler<AdjustStockCommand, AdjustStockResult>
{
    public async Task<AdjustStockResult> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
    {
        if ((request.Delta is null) == (request.SetTo is null))
        {
            return AdjustStockResult.Rejected("stock.invalid_adjustment");
        }

        // Order and order-cancel movements are written by the order flow (BR-2), never by hand.
        if (request.Reason is StockReason.Order or StockReason.OrderCancel)
        {
            return AdjustStockResult.Rejected("stock.reason_reserved");
        }

        var product = await inventory.FindAsync(request.ProductId, cancellationToken);

        if (product is null)
        {
            return AdjustStockResult.Rejected("product.not_found");
        }

        var delta = request.Delta ?? request.SetTo!.Value - product.StockQty;

        if (product.StockQty + delta < 0)
        {
            return AdjustStockResult.Rejected("stock.insufficient");
        }

        product.StockQty += delta;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await inventory.AddMovementAsync(
            new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                Delta = delta,
                QtyAfter = product.StockQty,
                Reason = request.Reason,
                Note = request.Note,
                CreatedBy = currentUser.UserId,
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

        await inventory.SaveChangesAsync(cancellationToken);

        return AdjustStockResult.Done(product.StockQty);
    }
}
