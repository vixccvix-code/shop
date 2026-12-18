using MediatR;

namespace Shop.Application.Orders;

public sealed record TrackedOrderItem(string NameAr, int Quantity, decimal LineTotal);

public sealed record TrackedOrder(
    string OrderNumber,
    string Status,
    decimal Total,
    string Currency,
    DateTimeOffset CreatedAt,
    string City,
    string? Area,
    IReadOnlyList<TrackedOrderItem> Items,
    IReadOnlyList<string> Timeline);

/// <summary>
/// 08 line 59: the guest lookup. The phone number is part of the key, so an order number alone does not
/// reveal a stranger's address and totals.
/// </summary>
public sealed record TrackOrderQuery(string OrderNumber, string Phone) : IRequest<TrackedOrder?>;
