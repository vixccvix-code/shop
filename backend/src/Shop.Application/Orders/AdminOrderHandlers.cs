using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Orders;

namespace Shop.Application.Orders;

public sealed class AdminOrdersQueryHandler(IOrderRepository orders) : IRequestHandler<AdminOrdersQuery, IReadOnlyList<AdminOrderListItem>>
{
    public async Task<IReadOnlyList<AdminOrderListItem>> Handle(AdminOrdersQuery request, CancellationToken cancellationToken) =>
        (await orders.SearchAsync(request.Status, request.Q, request.From, request.To, request.Page, request.PageSize, cancellationToken))
            .Select(order => new AdminOrderListItem(
                order.Id,
                order.OrderNumber,
                TrackOrderQueryHandler.Wire(order.Status),
                order.CustomerName,
                order.CustomerPhone,
                order.City,
                order.Total,
                order.Currency,
                order.Items.Count,
                order.CreatedAt))
            .ToList();
}

public sealed class AdminOrderQueryHandler(IOrderRepository orders) : IRequestHandler<AdminOrderQuery, AdminOrderDetail?>
{
    public async Task<AdminOrderDetail?> Handle(AdminOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(request.Id, cancellationToken);

        return order is null ? null : ToDetail(order);
    }

    internal static AdminOrderDetail ToDetail(Order order) => new(
        order.Id,
        order.OrderNumber,
        TrackOrderQueryHandler.Wire(order.Status),
        order.CustomerName,
        order.CustomerPhone,
        order.CustomerEmail,
        order.City,
        order.Area,
        order.AddressLine,
        order.Notes,
        order.InternalNote,
        order.Subtotal,
        order.DiscountTotal,
        order.ShippingFee,
        order.Total,
        order.Currency,
        order.CouponCode,
        order.CreatedAt,
        order.Items.Select(item => new AdminOrderItem(item.ProductId, item.Sku, item.NameAr, item.ImageUrl, item.UnitPrice, item.ListPrice, item.Quantity, item.LineTotal)).ToList(),
        order.History.OrderBy(entry => entry.CreatedAt)
            .Select(entry => new AdminOrderHistoryEntry(
                entry.FromStatus is { } from ? TrackOrderQueryHandler.Wire(from) : null,
                TrackOrderQueryHandler.Wire(entry.ToStatus),
                entry.Note,
                entry.CreatedAt))
            .ToList());
}

/// <summary>
/// 08's status rules, applied with their consequences: a cancel puts the stock back (BR-2), the first
/// delivery raises sales_count and a return lowers it (BR-4), and every move writes a history row.
/// </summary>
public sealed class ChangeOrderStatusCommandHandler(IOrderRepository orders, IProductRepository products, ICurrentUser currentUser)
    : IRequestHandler<ChangeOrderStatusCommand, AdminOrderDetail?>
{
    public async Task<AdminOrderDetail?> Handle(ChangeOrderStatusCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.FindAsync(request.Id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (!Enum.TryParse<OrderStatus>(request.ToStatus.Replace("_", string.Empty), ignoreCase: true, out var to))
        {
            return null;
        }

        if (!OrderStatusRules.CanTransition(order.Status, to))
        {
            return null;
        }

        var from = order.Status;

        if (OrderStatusRules.RestoresStock(from, to))
        {
            foreach (var item in order.Items)
            {
                var product = await products.FindAsync(item.ProductId, cancellationToken);

                if (product is not null)
                {
                    product.StockQty += item.Quantity;
                }
            }
        }

        var delta = OrderStatusRules.SalesCountDelta(from, to);

        if (delta != 0)
        {
            foreach (var item in order.Items)
            {
                var product = await products.FindAsync(item.ProductId, cancellationToken);

                if (product is not null)
                {
                    product.SalesCount = Math.Max(0, product.SalesCount + delta);
                }
            }
        }

        var entry = new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = from,
            ToStatus = to,
            Note = request.Note,
            ChangedBy = currentUser.UserId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        order.Status = to;
        order.History.Add(entry);

        // Added explicitly: see IOrderRepository.AddHistoryAsync for why the collection alone is not enough.
        await orders.AddHistoryAsync(entry, cancellationToken);
        await orders.SaveChangesAsync(cancellationToken);

        return AdminOrderQueryHandler.ToDetail(order);
    }
}
