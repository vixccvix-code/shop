using Shop.Domain.Promotions;

namespace Shop.Application.Common.Interfaces;

public interface ICouponRepository
{
    Task<Coupon?> FindByCodeAsync(string code, CancellationToken cancellationToken);

    Task<Coupon?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Coupon>> AllAsync(CancellationToken cancellationToken);

    Task AddAsync(Coupon coupon, CancellationToken cancellationToken);

    Task SaveAsync(Coupon coupon, CancellationToken cancellationToken);

    Task RemoveAsync(Coupon coupon, CancellationToken cancellationToken);
}
