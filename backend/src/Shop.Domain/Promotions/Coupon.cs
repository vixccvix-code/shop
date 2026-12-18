using Shop.Domain.Catalog;
using Shop.Domain.Common;

namespace Shop.Domain.Promotions;

/// <summary>07's coupons: a code, a discount, and the limits on when and how often it can be used.</summary>
public sealed class Coupon : AuditableEntity
{
    public string Code { get; set; } = string.Empty;

    public DiscountType Type { get; set; }

    public decimal Value { get; set; }

    public decimal? MinSubtotal { get; set; }

    public decimal? MaxDiscount { get; set; }

    public int? MaxUses { get; set; }

    public int UsedCount { get; set; }

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>The reason a code cannot be used, or null when it can.</summary>
    public string? RejectionAt(DateTimeOffset now, decimal subtotal) =>
        !IsActive ? "coupon.inactive"
        : StartsAt is { } start && start > now ? "coupon.not_started"
        : EndsAt is { } end && end < now ? "coupon.expired"
        : MaxUses is { } max && UsedCount >= max ? "coupon.exhausted"
        : MinSubtotal is { } min && subtotal < min ? "coupon.min_subtotal"
        : null;

    /// <summary>The discount this coupon gives on a subtotal, never more than the subtotal or its own cap.</summary>
    public decimal DiscountFor(decimal subtotal)
    {
        var raw = Type == DiscountType.Percent ? Math.Round(subtotal * Value / 100m, 2) : Value;

        if (MaxDiscount is { } cap)
        {
            raw = Math.Min(raw, cap);
        }

        return Math.Min(raw, subtotal);
    }
}
