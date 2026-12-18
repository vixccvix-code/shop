using MediatR;
using Shop.Domain.Settings;

namespace Shop.Application.Shipping;

public sealed class GetShippingQuoteQueryHandler(IShippingRepository shipping)
    : IRequestHandler<GetShippingQuoteQuery, ShippingQuote>
{
    public async Task<ShippingQuote> Handle(GetShippingQuoteQuery request, CancellationToken cancellationToken)
    {
        var zones = await shipping.ZonesAsync(cancellationToken);

        // The most specific zone wins: a city with an area before the city alone.
        var zone = zones
            .Where(candidate => candidate.IsActive && string.Equals(candidate.City, request.City.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(candidate => string.Equals(candidate.Area, request.Area?.Trim(), StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault();

        var fee = zone?.Fee ?? 0m;
        var threshold = await shipping.FreeShippingThresholdAsync(cancellationToken);
        var free = threshold is { } limit && request.Subtotal >= limit;

        return new ShippingQuote(
            free ? 0m : fee,
            free,
            threshold,
            zone?.EtaTextAr,
            zone?.City,
            zone?.Area);
    }
}

public sealed class GetShippingZonesQueryHandler(IShippingRepository shipping)
    : IRequestHandler<GetShippingZonesQuery, IReadOnlyList<ShippingZoneView>>
{
    public async Task<IReadOnlyList<ShippingZoneView>> Handle(GetShippingZonesQuery request, CancellationToken cancellationToken) =>
        (await shipping.ZonesAsync(cancellationToken))
            .Where(zone => zone.IsActive)
            .Select(zone => new ShippingZoneView(zone.Id, zone.City, zone.Area, zone.Fee, zone.EtaTextAr, zone.EtaTextEn, zone.IsActive))
            .ToList();
}

public sealed class CreateShippingZoneCommandHandler(IShippingRepository shipping) : IRequestHandler<CreateShippingZoneCommand, ShippingZoneView>
{
    public async Task<ShippingZoneView> Handle(CreateShippingZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = new ShippingZone
        {
            Id = Guid.NewGuid(),
            City = request.Zone.City.Trim(),
            Area = request.Zone.Area?.Trim(),
            Fee = request.Zone.Fee,
            EtaTextAr = request.Zone.EtaTextAr,
            EtaTextEn = request.Zone.EtaTextEn,
            IsActive = request.Zone.IsActive,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await shipping.AddZoneAsync(zone, cancellationToken);
        await shipping.SaveZoneAsync(zone, cancellationToken);

        return new ShippingZoneView(zone.Id, zone.City, zone.Area, zone.Fee, zone.EtaTextAr, zone.EtaTextEn, zone.IsActive);
    }
}

public sealed class UpdateShippingZoneCommandHandler(IShippingRepository shipping) : IRequestHandler<UpdateShippingZoneCommand, ShippingZoneView?>
{
    public async Task<ShippingZoneView?> Handle(UpdateShippingZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = await shipping.FindZoneAsync(request.Id, cancellationToken);

        if (zone is null)
        {
            return null;
        }

        zone.City = request.Zone.City.Trim();
        zone.Area = request.Zone.Area?.Trim();
        zone.Fee = request.Zone.Fee;
        zone.EtaTextAr = request.Zone.EtaTextAr;
        zone.EtaTextEn = request.Zone.EtaTextEn;
        zone.IsActive = request.Zone.IsActive;

        await shipping.SaveZoneAsync(zone, cancellationToken);

        return new ShippingZoneView(zone.Id, zone.City, zone.Area, zone.Fee, zone.EtaTextAr, zone.EtaTextEn, zone.IsActive);
    }
}

public sealed class DeleteShippingZoneCommandHandler(IShippingRepository shipping) : IRequestHandler<DeleteShippingZoneCommand, bool>
{
    public async Task<bool> Handle(DeleteShippingZoneCommand request, CancellationToken cancellationToken)
    {
        var zone = await shipping.FindZoneAsync(request.Id, cancellationToken);

        if (zone is null)
        {
            return false;
        }

        await shipping.RemoveZoneAsync(zone, cancellationToken);

        return true;
    }
}
