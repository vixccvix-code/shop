using Shop.Domain.System;

namespace Shop.Application.Common.Interfaces;

/// <summary>The single store_identity row (11 §3) and the cache the public settings live in.</summary>
public interface IStoreIdentityStore
{
    Task<StoreIdentity> GetAsync(CancellationToken cancellationToken);

    Task<StoreIdentity> UpdateAsync(StoreIdentity identity, CancellationToken cancellationToken);
}

/// <summary>11 §5.3: settings:public is cached and invalidated on save.</summary>
public interface ISettingsCache
{
    bool TryGet<T>(out T? value);

    void Set<T>(T value);

    void Invalidate();
}
