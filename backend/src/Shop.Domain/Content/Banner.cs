using Shop.Domain.Common;

namespace Shop.Domain.Content;

/// <summary>07 line 233: a banner in the hero slider, a promo row or a campaign slot.</summary>
public sealed class Banner : AuditableEntity
{
    public string? TitleAr { get; set; }

    public string? TitleEn { get; set; }

    public string? SubtitleAr { get; set; }

    public string? SubtitleEn { get; set; }

    public string? ButtonTextAr { get; set; }

    public string? ButtonTextEn { get; set; }

    public string ImageDesktopUrl { get; set; } = string.Empty;

    public string? ImageMobileUrl { get; set; }

    public BannerToken BgToken { get; set; } = BannerToken.BrandSoft;

    public string? BadgeTextAr { get; set; }

    public string? BadgeTextEn { get; set; }

    public BannerToken BadgeToken { get; set; } = BannerToken.DangerSoft;

    public BannerPlacement Placement { get; set; }

    public LinkType LinkType { get; set; } = LinkType.None;

    public string? LinkTarget { get; set; }

    public int SortOrder { get; set; }

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsDeleted { get; set; }

    /// <summary>07: a banner is shown only inside its window, when it is active and not deleted.</summary>
    public bool IsVisibleAt(DateTimeOffset now) =>
        !IsDeleted && IsActive && (StartsAt is null || StartsAt <= now) && (EndsAt is null || EndsAt >= now);
}
