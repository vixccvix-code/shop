using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Promotions;

namespace Shop.Infrastructure.Persistence;

public sealed class CouponRepository(ShopDbContext database) : ICouponRepository
{
    /// <summary>Codes are compared without case or surrounding space, so ORD10 and ord10 are the same code.</summary>
    public Task<Coupon?> FindByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = code.Trim().ToUpperInvariant();

        return database.Coupons.FirstOrDefaultAsync(coupon => coupon.Code.ToUpper() == normalized, cancellationToken);
    }

    public Task<Coupon?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Coupons.FirstOrDefaultAsync(coupon => coupon.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Coupon>> AllAsync(CancellationToken cancellationToken) =>
        await database.Coupons.AsNoTracking().OrderByDescending(coupon => coupon.CreatedAt).ToListAsync(cancellationToken);

    public async Task AddAsync(Coupon coupon, CancellationToken cancellationToken) =>
        await database.Coupons.AddAsync(coupon, cancellationToken);

    public async Task SaveAsync(Coupon coupon, CancellationToken cancellationToken)
    {
        coupon.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Coupon coupon, CancellationToken cancellationToken)
    {
        database.Coupons.Remove(coupon);
        await database.SaveChangesAsync(cancellationToken);
    }
}
