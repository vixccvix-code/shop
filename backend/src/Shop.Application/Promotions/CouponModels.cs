using MediatR;

namespace Shop.Application.Promotions;

public sealed record CouponValidation(bool Valid, decimal Discount, string? ErrorCode, string? Code);

/// <summary>08 line 55: {code, subtotal} → the discount, or why there is none.</summary>
public sealed record ValidateCouponQuery(string Code, decimal Subtotal) : IRequest<CouponValidation>;

public sealed record CouponView(Guid Id, string Code, string Type, decimal Value, decimal? MinSubtotal, decimal? MaxDiscount, int? MaxUses, int UsedCount, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, bool IsActive);

public sealed record AdminCouponsQuery : IRequest<IReadOnlyList<CouponView>>;

public sealed record CouponInput(string Code, string Type, decimal Value, decimal? MinSubtotal, decimal? MaxDiscount, int? MaxUses, DateTimeOffset? StartsAt, DateTimeOffset? EndsAt, bool IsActive);

public sealed record CreateCouponCommand(CouponInput Coupon) : IRequest<CouponView?>;

public sealed record UpdateCouponCommand(Guid Id, CouponInput Coupon) : IRequest<CouponView?>;

public sealed record DeleteCouponCommand(Guid Id) : IRequest<bool>;
