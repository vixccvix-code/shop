using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Shop.Application.Shipping;
using Shop.Domain.Settings;

namespace Shop.Infrastructure.Persistence;

public sealed class ShippingRepository(ShopDbContext database) : IShippingRepository
{
    public async Task<IReadOnlyList<ShippingZone>> ZonesAsync(CancellationToken cancellationToken) =>
        await database.ShippingZones.AsNoTracking().OrderBy(zone => zone.City).ThenBy(zone => zone.Area).ToListAsync(cancellationToken);

    public Task<ShippingZone?> FindZoneAsync(Guid id, CancellationToken cancellationToken) =>
        database.ShippingZones.FirstOrDefaultAsync(zone => zone.Id == id, cancellationToken);

    public async Task AddZoneAsync(ShippingZone zone, CancellationToken cancellationToken) =>
        await database.ShippingZones.AddAsync(zone, cancellationToken);

    public async Task SaveZoneAsync(ShippingZone zone, CancellationToken cancellationToken)
    {
        zone.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveZoneAsync(ShippingZone zone, CancellationToken cancellationToken)
    {
        database.ShippingZones.Remove(zone);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// BR-3: the free-shipping threshold comes from store_settings and nowhere else. If the row is absent or
    /// holds null, there is no free shipping at all — not a default, not a zero.
    /// </summary>
    public async Task<decimal?> FreeShippingThresholdAsync(CancellationToken cancellationToken)
    {
        var raw = await database.StoreSettings
            .AsNoTracking()
            .Where(setting => setting.Key == StoreSetting.FreeShippingThresholdKey)
            .Select(setting => setting.Value)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(raw);

            return document.RootElement.ValueKind == JsonValueKind.Number ? document.RootElement.GetDecimal() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
