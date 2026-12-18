using Shop.Application.Common;

namespace Shop.Application.Inventory;

public sealed record InventoryItem(
    Guid ProductId,
    string Sku,
    string NameAr,
    int StockQty,
    int LowStockThreshold,
    bool IsLow,
    Shop.Domain.Catalog.ProductStatus Status);

public sealed record StockMovementItem(
    Guid Id,
    int Delta,
    int QtyAfter,
    Shop.Domain.Inventory.StockReason Reason,
    string? Note,
    Guid? CreatedBy,
    DateTimeOffset CreatedAt);

/// <summary>08: GET /admin/inventory.</summary>
public sealed record InventoryListQuery(int Page = 1, int PageSize = 20, bool LowStockOnly = false, string? Q = null)
    : MediatR.IRequest<PagedResult<InventoryItem>>;

/// <summary>08: GET /admin/inventory/{productId}/movements.</summary>
public sealed record StockMovementsQuery(Guid ProductId) : MediatR.IRequest<IReadOnlyList<StockMovementItem>>;

/// <summary>
/// 08: PATCH /admin/inventory/{productId} with {delta|setTo, reason, note}. Exactly one of delta or
/// setTo; the resulting quantity can never go below zero (BR-2 keeps stock_qty honest).
/// </summary>
public sealed record AdjustStockCommand(
    Guid ProductId,
    int? Delta,
    int? SetTo,
    Shop.Domain.Inventory.StockReason Reason,
    string? Note) : MediatR.IRequest<AdjustStockResult>;

public sealed record AdjustStockResult(bool Adjusted, int? QtyAfter, string? ErrorCode)
{
    public static AdjustStockResult Done(int qtyAfter) => new(true, qtyAfter, null);

    public static AdjustStockResult Rejected(string errorCode) => new(false, null, errorCode);
}
