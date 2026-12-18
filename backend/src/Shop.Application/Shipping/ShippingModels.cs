using MediatR;

namespace Shop.Application.Shipping;

public sealed record ShippingZoneView(Guid Id, string City, string? Area, decimal Fee, string? EtaTextAr, string? EtaTextEn, bool IsActive);

public sealed record ShippingQuote(decimal Fee, bool FreeShippingApplied, decimal? FreeShippingThreshold, string? EtaTextAr, string? City, string? Area);

/// <summary>08 line 56: the fee for a city and area, with the free-shipping threshold applied.</summary>
public sealed record GetShippingQuoteQuery(string City, string? Area, decimal Subtotal) : IRequest<ShippingQuote>;

public sealed record GetShippingZonesQuery : IRequest<IReadOnlyList<ShippingZoneView>>;

public sealed record ShippingZoneInput(string City, string? Area, decimal Fee, string? EtaTextAr, string? EtaTextEn, bool IsActive);

public sealed record CreateShippingZoneCommand(ShippingZoneInput Zone) : IRequest<ShippingZoneView>;

public sealed record UpdateShippingZoneCommand(Guid Id, ShippingZoneInput Zone) : IRequest<ShippingZoneView?>;

public sealed record DeleteShippingZoneCommand(Guid Id) : IRequest<bool>;
