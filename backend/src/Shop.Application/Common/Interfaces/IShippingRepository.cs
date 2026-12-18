using Shop.Domain.Settings;

namespace Shop.Application.Shipping;

public interface IShippingRepository
{
    Task<IReadOnlyList<Shop.Domain.Settings.ShippingZone>> ZonesAsync(CancellationToken cancellationToken);

    Task<Shop.Domain.Settings.ShippingZone?> FindZoneAsync(Guid id, CancellationToken cancellationToken);

    Task AddZoneAsync(Shop.Domain.Settings.ShippingZone zone, CancellationToken cancellationToken);

    Task SaveZoneAsync(Shop.Domain.Settings.ShippingZone zone, CancellationToken cancellationToken);

    Task RemoveZoneAsync(Shop.Domain.Settings.ShippingZone zone, CancellationToken cancellationToken);

    /// <summary>BR-3: this is the only read of the free-shipping threshold in the codebase.</summary>
    Task<decimal?> FreeShippingThresholdAsync(CancellationToken cancellationToken);
}
