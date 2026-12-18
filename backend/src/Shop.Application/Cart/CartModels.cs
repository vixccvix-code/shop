using MediatR;

namespace Shop.Application.Cart;

public sealed record CartLineInput(Guid ProductId, int Qty);

/// <summary>08 line 54: one line as the API sees it after re-pricing and a stock check.</summary>
public sealed record CartLineView(
    Guid ProductId,
    string Slug,
    string NameAr,
    string? ImageUrl,
    int Qty,
    decimal UnitPrice,
    decimal SalePrice,
    decimal LineTotal,
    int AvailableStock,
    bool InStock,
    string? Problem);

public sealed record CartView(
    IReadOnlyList<CartLineView> Lines,
    decimal Subtotal,
    decimal DiscountTotal,
    int ItemCount,
    IReadOnlyList<Guid> RemovedProductIds);

/// <summary>
/// The cart itself lives on the client (08 line 54); this endpoint re-prices it and reports what changed,
/// so a price or a stock level that moved while the shopper was away cannot reach an order unchecked.
/// </summary>
public sealed record ValidateCartQuery(IReadOnlyList<CartLineInput> Lines) : IRequest<CartView>;
