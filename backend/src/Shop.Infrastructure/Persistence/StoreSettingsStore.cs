using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Settings;

namespace Shop.Infrastructure.Persistence;

public sealed class StoreSettingsStore(ShopDbContext database) : IStoreSettingsStore
{
    public async Task<string?> ReadAsync(string key, CancellationToken cancellationToken) =>
        await database.StoreSettings.AsNoTracking().Where(setting => setting.Key == key).Select(setting => setting.Value).FirstOrDefaultAsync(cancellationToken);

    public async Task WriteAsync(string key, string json, CancellationToken cancellationToken)
    {
        var existing = await database.StoreSettings.FirstOrDefaultAsync(setting => setting.Key == key, cancellationToken);

        if (existing is null)
        {
            await database.StoreSettings.AddAsync(new StoreSetting
            {
                Key = key,
                Value = json,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            }, cancellationToken);
        }
        else
        {
            existing.Value = json;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await database.SaveChangesAsync(cancellationToken);
    }
}
