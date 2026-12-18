namespace Shop.Domain.Orders;

/// <summary>07 line 19: the seven states an order moves through.</summary>
public enum OrderStatus
{
    New,
    Confirmed,
    Processing,
    OutForDelivery,
    Delivered,
    Cancelled,
    Returned
}

/// <summary>
/// 08's transition rules, in one place so the order endpoint, the admin screen and any future job cannot
/// disagree: new → confirmed → processing → out_for_delivery → delivered, cancelled from any state before
/// delivered, returned only after delivered.
/// </summary>
public static class OrderStatusRules
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Allowed = new()
    {
        [OrderStatus.New] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Processing, OrderStatus.Cancelled],
        [OrderStatus.Processing] = [OrderStatus.OutForDelivery, OrderStatus.Cancelled],
        [OrderStatus.OutForDelivery] = [OrderStatus.Delivered, OrderStatus.Cancelled],
        [OrderStatus.Delivered] = [OrderStatus.Returned],
        [OrderStatus.Cancelled] = [],
        [OrderStatus.Returned] = []
    };

    public static bool CanTransition(OrderStatus from, OrderStatus to) =>
        Allowed.TryGetValue(from, out var next) && next.Contains(to);

    /// <summary>BR-2: the stock comes back on cancel and on nothing else.</summary>
    public static bool RestoresStock(OrderStatus from, OrderStatus to) =>
        to == OrderStatus.Cancelled && from != OrderStatus.Cancelled;

    /// <summary>BR-4: sales_count rises on the first delivered and falls on a return.</summary>
    public static int SalesCountDelta(OrderStatus from, OrderStatus to) =>
        to == OrderStatus.Delivered && from != OrderStatus.Delivered ? 1
        : to == OrderStatus.Returned ? -1
        : 0;
}
