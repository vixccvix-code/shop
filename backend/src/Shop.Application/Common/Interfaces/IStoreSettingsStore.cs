namespace Shop.Application.Common.Interfaces;

/// <summary>
/// The key/value store_settings table (07), for the settings that are not the store's identity. The
/// free-shipping threshold already reads through its own repository; this is for the rest, starting with the
/// contact block the storefront's footer shows.
/// </summary>
public interface IStoreSettingsStore
{
    Task<string?> ReadAsync(string key, CancellationToken cancellationToken);

    Task WriteAsync(string key, string json, CancellationToken cancellationToken);
}
