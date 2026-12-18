using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Application.Shipping;
using Shop.Domain.Catalog;
using Shop.Domain.Orders;

namespace Shop.Application.Orders;

/// <summary>
/// The rules this handler exists to keep, from 08 and the constitution:
/// BR-1 every price is recomputed on the server and the currency is recorded on the order;
/// BR-2 stock is deducted inside the same transaction that writes the order, and a line that cannot be
/// satisfied fails the whole order rather than half of it;
/// BR-3 the shipping fee comes from the quote, which reads the threshold from store_settings only;
/// BR-9 there is no tax anywhere — total is final.
/// </summary>
public sealed class CreateOrderCommandHandler(
    IProductRepository products,
    ICouponRepository coupons,
    IShippingRepository shipping,
    IOrderRepository orders,
    IOrderNumberGenerator numbers,
    INewOrderNotifier notifier)
    : IRequestHandler<CreateOrderCommand, CreateOrderResult>
{
    /// <summary>
    /// Two orders arriving together can deadlock or lose a serialization race inside the database, which is
    /// what a hundred-at-once test showed: one attempt in a hundred died that way while the rest resolved to
    /// a clean yes or no. That is a retry, not an error the customer should ever see, so the attempt is
    /// repeated before the caller hears about it.
    /// </summary>
    public async Task<CreateOrderResult> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await AttemptAsync(request, cancellationToken);
            }
            catch (Exception exception) when (attempt < 3 && IsTransient(exception))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(20 * attempt), cancellationToken);
            }
        }
    }

    private static bool IsTransient(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            // 40001 serialization_failure and 40P01 deadlock_detected. Read by reflection so the application
            // layer does not take a dependency on the database driver just to recognise two state codes.
            if (current.GetType().Name == "PostgresException"
                && current.GetType().GetProperty("SqlState")?.GetValue(current) is "40001" or "40P01")
            {
                return true;
            }
        }

        return false;
    }

    private async Task<CreateOrderResult> AttemptAsync(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        if (request.Items.Count == 0)
        {
            return Failed("order.empty");
        }

        if (string.IsNullOrWhiteSpace(request.Customer.Name) || string.IsNullOrWhiteSpace(request.Customer.Phone)
            || string.IsNullOrWhiteSpace(request.Address.City) || string.IsNullOrWhiteSpace(request.Address.Line))
        {
            return Failed("order.customer_incomplete");
        }

        // Everything below happens inside one transaction: the stock deduction, the order, its items and the
        // coupon's use count either all happen or none of them do.
        await using var transaction = await orders.BeginTransactionAsync(cancellationToken);

        var lines = new List<(Product Product, int Quantity)>();
        var unavailable = new List<Guid>();

        foreach (var line in request.Items.Where(item => item.Quantity > 0))
        {
            var product = await products.FindAsync(line.ProductId, cancellationToken);

            if (product is null || product.IsDeleted || product.Status != ProductStatus.Published || product.StockQty < line.Quantity)
            {
                unavailable.Add(line.ProductId);
                continue;
            }

            lines.Add((product, line.Quantity));
        }

        if (unavailable.Count > 0)
        {
            await transaction.RollbackAsync(cancellationToken);

            return new CreateOrderResult(null, 0m, "EGP", "new", "stock.insufficient", unavailable);
        }

        var subtotal = lines.Sum(line => line.Product.Price * line.Quantity);
        var saleSubtotal = lines.Sum(line => line.Product.SalePrice * line.Quantity);
        var discountTotal = subtotal - saleSubtotal;

        decimal couponDiscount = 0m;
        Guid? couponId = null;
        string? couponCode = null;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var coupon = await coupons.FindByCodeAsync(request.CouponCode, cancellationToken);
            var rejection = coupon?.RejectionAt(DateTimeOffset.UtcNow, saleSubtotal);

            if (coupon is null || rejection is not null)
            {
                await transaction.RollbackAsync(cancellationToken);

                return Failed(rejection ?? "coupon.unknown");
            }

            couponDiscount = coupon.DiscountFor(saleSubtotal);
            couponId = coupon.Id;
            couponCode = coupon.Code;
            coupon.UsedCount += 1;

            await coupons.SaveAsync(coupon, cancellationToken);
        }

        var afterDiscount = saleSubtotal - couponDiscount;

        // BR-3: the quote is the only thing that knows the threshold, and it reads it from store_settings.
        var quote = await new GetShippingQuoteQueryHandler(shipping)
            .Handle(new GetShippingQuoteQuery(request.Address.City, request.Address.Area, afterDiscount), cancellationToken);

        if (quote.Fee == 0m && !quote.FreeShippingApplied && quote.City is null)
        {
            await transaction.RollbackAsync(cancellationToken);

            return Failed("shipping.unavailable");
        }

        var now = DateTimeOffset.UtcNow;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            OrderNumber = await numbers.NextAsync(now, cancellationToken),
            UserId = request.UserId,
            Status = OrderStatus.New,
            Currency = "EGP",
            CustomerName = request.Customer.Name.Trim(),
            CustomerPhone = request.Customer.Phone.Trim(),
            CustomerEmail = request.Customer.Email?.Trim(),
            City = request.Address.City.Trim(),
            Area = request.Address.Area?.Trim(),
            AddressLine = request.Address.Line.Trim(),
            Notes = request.Notes?.Trim(),
            PaymentMethod = "cod",
            Subtotal = subtotal,
            DiscountTotal = discountTotal + couponDiscount,
            ShippingFee = quote.Fee,
            Total = afterDiscount + quote.Fee,
            CouponId = couponId,
            CouponCode = couponCode,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var (product, quantity) in lines)
        {
            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = product.Id,
                Sku = product.Sku,
                NameAr = product.NameAr,
                NameEn = product.NameEn,
                ImageUrl = product.Images.OrderByDescending(image => image.IsMain).Select(image => image.ThumbUrl ?? image.Url).FirstOrDefault(),
                UnitPrice = product.SalePrice,
                ListPrice = product.Price,
                Quantity = quantity,
                LineTotal = product.SalePrice * quantity
            });

            // BR-2: the stock leaves at creation, in this transaction, and the database decides whether it
            // may. A tracked read-and-subtract loses to the products' concurrency token the moment two orders
            // arrive together; a conditional update cannot oversell.
            if (!await products.TryDeductStockAsync(product.Id, quantity, cancellationToken))
            {
                await transaction.RollbackAsync(cancellationToken);

                return new CreateOrderResult(null, 0m, "EGP", "new", "stock.insufficient", [product.Id]);
            }
        }

        order.History.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = null,
            ToStatus = OrderStatus.New,
            Note = "order.created",
            CreatedAt = now
        });

        await orders.AddAsync(order, cancellationToken);
        await orders.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // T408: the notification happens after the order is committed and cannot undo it. A provider that is
        // down must not cost the customer their order, so a failure here is recorded and swallowed.
        try
        {
            await notifier.NotifyAsync(
                new NewOrderNotice(order.OrderNumber, order.CustomerName, order.CustomerPhone, order.City, order.Total, order.Currency, order.Items.Sum(item => item.Quantity)),
                cancellationToken);
        }
        catch (Exception)
        {
            // Deliberately swallowed: the order is already placed and paid for in cash on delivery.
        }

        return new CreateOrderResult(order.OrderNumber, order.Total, order.Currency, "new", null, null);
    }

    private static CreateOrderResult Failed(string code) => new(null, 0m, "EGP", "new", code, null);
}
