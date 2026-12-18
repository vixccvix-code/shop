using MediatR;

namespace Shop.Application.Orders;

public sealed record AdminOrderListItem(
    Guid Id,
    string OrderNumber,
    string Status,
    string CustomerName,
    string CustomerPhone,
    string City,
    decimal Total,
    string Currency,
    int ItemCount,
    DateTimeOffset CreatedAt);

public sealed record AdminOrderDetail(
    Guid Id,
    string OrderNumber,
    string Status,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    string City,
    string? Area,
    string AddressLine,
    string? Notes,
    string? InternalNote,
    decimal Subtotal,
    decimal DiscountTotal,
    decimal ShippingFee,
    decimal Total,
    string Currency,
    string? CouponCode,
    DateTimeOffset CreatedAt,
    IReadOnlyList<AdminOrderItem> Items,
    IReadOnlyList<AdminOrderHistoryEntry> History);

public sealed record AdminOrderItem(Guid ProductId, string Sku, string NameAr, string? ImageUrl, decimal UnitPrice, decimal ListPrice, int Quantity, decimal LineTotal);

public sealed record AdminOrderHistoryEntry(string? FromStatus, string ToStatus, string? Note, DateTimeOffset CreatedAt);

public sealed record AdminOrdersQuery(string? Status, string? Q, DateTimeOffset? From, DateTimeOffset? To, int Page = 1, int PageSize = 20)
    : IRequest<IReadOnlyList<AdminOrderListItem>>;

public sealed record AdminOrderQuery(Guid Id) : IRequest<AdminOrderDetail?>;

public sealed record ChangeOrderStatusCommand(Guid Id, string ToStatus, string? Note) : IRequest<AdminOrderDetail?>;
