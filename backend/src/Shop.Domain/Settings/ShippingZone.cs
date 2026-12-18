using Shop.Domain.Common;

namespace Shop.Domain.Settings;

/// <summary>
/// 07's shipping_zones. Fees and a duration only: the free-shipping threshold is not here, because BR-3
/// makes store_settings.free_shipping_threshold the single place for it.
/// </summary>
public sealed class ShippingZone : AuditableEntity
{
    public string City { get; set; } = string.Empty;

    public string? Area { get; set; }

    public decimal Fee { get; set; }

    public string? EtaTextAr { get; set; }

    public string? EtaTextEn { get; set; }

    public bool IsActive { get; set; } = true;
}
