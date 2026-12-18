using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Orders;

namespace Shop.Application.Orders;

public sealed class TrackOrderQueryHandler(IOrderRepository orders) : IRequestHandler<TrackOrderQuery, TrackedOrder?>
{
    public async Task<TrackedOrder?> Handle(TrackOrderQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.OrderNumber) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return null;
        }

        var order = await orders.FindByNumberAsync(request.OrderNumber.Trim().ToUpperInvariant(), cancellationToken);

        // Both halves must match: an order number on its own is guessable, a phone number alone is not unique.
        if (order is null || !string.Equals(Normalize(order.CustomerPhone), Normalize(request.Phone), StringComparison.Ordinal))
        {
            return null;
        }

        return new TrackedOrder(
            order.OrderNumber,
            Wire(order.Status),
            order.Total,
            order.Currency,
            order.CreatedAt,
            order.City,
            order.Area,
            order.Items.Select(item => new TrackedOrderItem(item.NameAr, item.Quantity, item.LineTotal)).ToList(),
            order.History.OrderBy(entry => entry.CreatedAt).Select(entry => Wire(entry.ToStatus)).ToList());
    }

    private static string Normalize(string phone) => new(phone.Where(char.IsDigit).ToArray());

    internal static string Wire(OrderStatus status) => status switch
    {
        OrderStatus.OutForDelivery => "out_for_delivery",
        _ => status.ToString().ToLowerInvariant()
    };
}
