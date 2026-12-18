namespace Shop.Domain.System;

/// <summary>
/// 11 §3: one row, not key/value, so the database enforces the constraints instead of the code. The
/// id is fixed at 1 and a check constraint refuses anything else, which is what makes "single row" a
/// fact rather than a convention.
/// </summary>
public sealed class StoreIdentity
{
    public const short SingletonId = 1;

    public const string DefaultBrandColor = "#1F57BE";

    public short Id { get; set; } = SingletonId;

    public string StoreNameAr { get; set; } = string.Empty;

    public string? StoreNameEn { get; set; }

    public string? LogoUrl { get; set; }

    public string? LogoSquareUrl { get; set; }

    public string? FaviconUrl { get; set; }

    /// <summary>#RRGGBB. The one free colour value in the system, and it passes the contrast gate (11 §4).</summary>
    public string BrandColor { get; set; } = DefaultBrandColor;

    public StoreFont FontFamily { get; set; } = StoreFont.Cairo;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
