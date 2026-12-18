using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;
using Shop.Domain.Promotions;

namespace Shop.Application.Promotions;

public sealed class ValidateCouponQueryHandler(ICouponRepository coupons)
    : IRequestHandler<ValidateCouponQuery, CouponValidation>
{
    public async Task<CouponValidation> Handle(ValidateCouponQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
        {
            return new CouponValidation(false, 0m, "coupon.unknown", null);
        }

        var coupon = await coupons.FindByCodeAsync(request.Code, cancellationToken);

        if (coupon is null)
        {
            return new CouponValidation(false, 0m, "coupon.unknown", null);
        }

        var rejection = coupon.RejectionAt(DateTimeOffset.UtcNow, request.Subtotal);

        return rejection is not null
            ? new CouponValidation(false, 0m, rejection, coupon.Code)
            : new CouponValidation(true, coupon.DiscountFor(request.Subtotal), null, coupon.Code);
    }
}

public sealed class AdminCouponsQueryHandler(ICouponRepository coupons) : IRequestHandler<AdminCouponsQuery, IReadOnlyList<CouponView>>
{
    public async Task<IReadOnlyList<CouponView>> Handle(AdminCouponsQuery request, CancellationToken cancellationToken) =>
        (await coupons.AllAsync(cancellationToken)).Select(ToView).ToList();

    internal static CouponView ToView(Coupon coupon) => new(
        coupon.Id,
        coupon.Code,
        coupon.Type == DiscountType.Percent ? "percent" : "fixed",
        coupon.Value,
        coupon.MinSubtotal,
        coupon.MaxDiscount,
        coupon.MaxUses,
        coupon.UsedCount,
        coupon.StartsAt,
        coupon.EndsAt,
        coupon.IsActive);
}

public sealed class CreateCouponCommandHandler(ICouponRepository coupons) : IRequestHandler<CreateCouponCommand, CouponView?>
{
    public async Task<CouponView?> Handle(CreateCouponCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Coupon.Code) || request.Coupon.Value <= 0)
        {
            return null;
        }

        if (await coupons.FindByCodeAsync(request.Coupon.Code, cancellationToken) is not null)
        {
            return null;
        }

        var coupon = new Coupon
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        Apply(coupon, request.Coupon);

        await coupons.AddAsync(coupon, cancellationToken);
        await coupons.SaveAsync(coupon, cancellationToken);

        return AdminCouponsQueryHandler.ToView(coupon);
    }

    internal static void Apply(Coupon coupon, CouponInput input)
    {
        coupon.Code = input.Code.Trim().ToUpperInvariant();
        coupon.Type = string.Equals(input.Type, "percent", StringComparison.OrdinalIgnoreCase) ? DiscountType.Percent : DiscountType.Fixed;
        coupon.Value = input.Value;
        coupon.MinSubtotal = input.MinSubtotal;
        coupon.MaxDiscount = input.MaxDiscount;
        coupon.MaxUses = input.MaxUses;
        coupon.StartsAt = input.StartsAt;
        coupon.EndsAt = input.EndsAt;
        coupon.IsActive = input.IsActive;
    }
}

public sealed class UpdateCouponCommandHandler(ICouponRepository coupons) : IRequestHandler<UpdateCouponCommand, CouponView?>
{
    public async Task<CouponView?> Handle(UpdateCouponCommand request, CancellationToken cancellationToken)
    {
        var coupon = await coupons.FindAsync(request.Id, cancellationToken);

        if (coupon is null)
        {
            return null;
        }

        CreateCouponCommandHandler.Apply(coupon, request.Coupon);
        await coupons.SaveAsync(coupon, cancellationToken);

        return AdminCouponsQueryHandler.ToView(coupon);
    }
}

public sealed class DeleteCouponCommandHandler(ICouponRepository coupons) : IRequestHandler<DeleteCouponCommand, bool>
{
    public async Task<bool> Handle(DeleteCouponCommand request, CancellationToken cancellationToken)
    {
        var coupon = await coupons.FindAsync(request.Id, cancellationToken);

        if (coupon is null)
        {
            return false;
        }

        await coupons.RemoveAsync(coupon, cancellationToken);

        return true;
    }
}
