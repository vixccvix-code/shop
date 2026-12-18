using Shop.Domain.System;

namespace Shop.Application.Identity;

/// <summary>11 §6: what GET /settings/public publishes about the store's identity.</summary>
public sealed record PublicIdentity(
    string StoreName,
    string? LogoUrl,
    string? LogoSquareUrl,
    string? FaviconUrl,
    string BrandColor,
    IReadOnlyDictionary<int, string> BrandScale,
    string FontFamily);

public sealed record PublicSettings(PublicIdentity Identity);

/// <summary>11 §6: the admin's view adds the English name, which the public one does not need.</summary>
public sealed record AdminIdentity(
    string StoreNameAr,
    string? StoreNameEn,
    string? LogoUrl,
    string? LogoSquareUrl,
    string? FaviconUrl,
    string BrandColor,
    IReadOnlyDictionary<int, string> BrandScale,
    string FontFamily,
    DateTimeOffset UpdatedAt);

public sealed record AdminSettings(AdminIdentity Identity);

public sealed record UpdateStoreIdentityInput(
    string StoreNameAr,
    string? StoreNameEn,
    string BrandColor,
    string FontFamily);

public sealed record UpdateStoreIdentityResult(AdminIdentity? Identity, string? ErrorCode, ContrastReport? Contrast);

public sealed record PreviewStoreIdentityInput(string BrandColor, string? FontFamily);

public sealed record PreviewStoreIdentityResult(ContrastReport Contrast, IReadOnlyDictionary<int, string> BrandScale);

public static class StoreFonts
{
    /// <summary>The wire names 11 §2 uses, which are the enum's snake_case names.</summary>
    public static string ToWire(this StoreFont font) => font switch
    {
        StoreFont.IbmPlexSansArabic => "ibm_plex_sans_arabic",
        StoreFont.Tajawal => "tajawal",
        _ => "cairo"
    };

    public static StoreFont? Parse(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "cairo" => StoreFont.Cairo,
        "ibm_plex_sans_arabic" => StoreFont.IbmPlexSansArabic,
        "tajawal" => StoreFont.Tajawal,
        _ => null
    };
}
