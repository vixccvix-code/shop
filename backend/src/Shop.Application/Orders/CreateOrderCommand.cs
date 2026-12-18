using MediatR;

namespace Shop.Application.Orders;

public sealed record OrderCustomer(string Name, string Phone, string? Email);

public sealed record OrderAddress(string City, string? Area, string Line);

public sealed record OrderLineInput(Guid ProductId, int Quantity);

/// <summary>
/// 08's POST /orders body. The client sends product ids and quantities only — every price, the discount
/// and the shipping fee are recomputed here, because a price that arrives from a browser is a suggestion.
/// </summary>
public sealed record CreateOrderCommand(
    OrderCustomer Customer,
    OrderAddress Address,
    string? Notes,
    string? CouponCode,
    IReadOnlyList<OrderLineInput> Items,
    Guid? UserId = null) : IRequest<CreateOrderResult>;

public sealed record CreateOrderResult(
    string? OrderNumber,
    decimal Total,
    string Currency,
    string Status,
    string? ErrorCode,
    IReadOnlyList<Guid>? UnavailableProductIds);
