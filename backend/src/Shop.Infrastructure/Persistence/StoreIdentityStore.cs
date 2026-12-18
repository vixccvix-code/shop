using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.System;

namespace Shop.Infrastructure.Persistence;

public sealed class StoreIdentityStore(ShopDbContext database) : IStoreIdentityStore
{
    public async Task<StoreIdentity> GetAsync(CancellationToken cancellationToken) =>
        await database.StoreIdentities.SingleAsync(identity => identity.Id == StoreIdentity.SingletonId, cancellationToken);

    public async Task<StoreIdentity> UpdateAsync(StoreIdentity identity, CancellationToken cancellationToken)
    {
        await database.SaveChangesAsync(cancellationToken);
        return identity;
    }
}
