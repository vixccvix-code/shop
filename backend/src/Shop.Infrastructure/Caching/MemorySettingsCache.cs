using Microsoft.Extensions.Caching.Memory;
using Shop.Application.Common.Interfaces;

namespace Shop.Infrastructure.Caching;

/// <summary>11 §5.3: one cache key, settings:public, dropped whenever the identity is saved.</summary>
public sealed class MemorySettingsCache(IMemoryCache cache) : ISettingsCache
{
    private const string Key = "settings:public";

    public bool TryGet<T>(out T? value) => cache.TryGetValue(Key, out value);

    public void Set<T>(T value) => cache.Set(Key, value, TimeSpan.FromMinutes(60));

    public void Invalidate() => cache.Remove(Key);
}
