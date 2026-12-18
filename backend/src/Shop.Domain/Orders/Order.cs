using Shop.Domain.Common;

namespace Shop.Domain.Orders;

/// <summary>07's orders: the header, with the money as it was agreed at the time.</summary>
public sealed class Order : AuditableEntity
{
    public string OrderNumber { get; set; } = string.Empty;

    public Guid? UserId { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.New;

    /// <summary>BR-1: recorded at creation so a future currency change cannot rewrite old orders.</summary>
    public string Currency { get; set; } = "EGP";

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerPhone { get; set; } = string.Empty;

    public string? CustomerEmail { get; set; }

    public string City { get; set; } = string.Empty;

    public string? Area { get; set; }

    public string AddressLine { get; set; } = string.Empty;

    public string? Notes { get; set; }

    /// <summary>Cash on delivery only in v1 (BR-9).</summary>
    public string PaymentMethod { get; set; } = "cod";

    public decimal Subtotal { get; set; }

    public decimal DiscountTotal { get; set; }

    public decimal ShippingFee { get; set; }

    /// <summary>Final and inclusive: there is no tax line in v1 (BR-9).</summary>
    public decimal Total { get; set; }

    public Guid? CouponId { get; set; }

    public string? CouponCode { get; set; }

    public string? InternalNote { get; set; }

    public List<OrderItem> Items { get; set; } = [];

    public List<OrderStatusHistory> History { get; set; } = [];
}

/// <summary>07's order_items: a snapshot, so a later price or name change cannot rewrite a past order.</summary>
public sealed class OrderItem
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string NameAr { get; set; } = string.Empty;

    public string? NameEn { get; set; }

    public string? ImageUrl { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal ListPrice { get; set; }

    public int Quantity { get; set; }

    public decimal LineTotal { get; set; }
}

public sealed class OrderStatusHistory
{
    public Guid Id { get; set; }

    public Guid OrderId { get; set; }

    public OrderStatus? FromStatus { get; set; }

    public OrderStatus ToStatus { get; set; }

    public string? Note { get; set; }

    public Guid? ChangedBy { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
