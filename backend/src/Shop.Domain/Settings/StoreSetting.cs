namespace Shop.Domain.Settings;

/// <summary>
/// 07's key/value store_settings. The table arrived with T402 because the free-shipping threshold it holds
/// is what that task needs; the general settings screen that edits the rest is T504 and stays there.
/// </summary>
public sealed class StoreSetting
{
    public const string FreeShippingThresholdKey = "free_shipping_threshold";

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = "null";

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
