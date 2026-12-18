using MediatR;
using Shop.Application.Catalog.Public;
using Shop.Domain.Content;

namespace Shop.Application.Content;

/// <summary>08 line 16: one section of GET /home, with its data already resolved.</summary>
public sealed record HomeBannerView(
    Guid Id,
    string? TitleAr,
    string? SubtitleAr,
    string? ButtonTextAr,
    string ImageDesktopUrl,
    string? ImageMobileUrl,
    string BgToken,
    string? BadgeTextAr,
    string BadgeToken,
    string LinkType,
    string? LinkTarget);

public sealed record HomeSectionView(
    Guid Id,
    string Type,
    string? TitleAr,
    string? SeeAllLink,
    IReadOnlyList<HomeBannerView> Banners,
    IReadOnlyList<ProductCard> Products,
    IReadOnlyList<Guid> CategoryIds,
    IReadOnlyList<Guid> BrandIds,
    string? Html,
    int AutoplayMs);

public sealed record HomePage(IReadOnlyList<HomeSectionView> Sections);

public sealed record GetHomeQuery(bool IncludeHidden = false) : IRequest<HomePage>;

public sealed record BannerInput(
    string? TitleAr,
    string? TitleEn,
    string? SubtitleAr,
    string? SubtitleEn,
    string? ButtonTextAr,
    string? ButtonTextEn,
    string ImageDesktopUrl,
    string? ImageMobileUrl,
    string BgToken,
    string? BadgeTextAr,
    string? BadgeTextEn,
    string BadgeToken,
    string Placement,
    string LinkType,
    string? LinkTarget,
    int SortOrder,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool IsActive);

public sealed record BannerView(Guid Id, BannerInput Banner);

public sealed record AdminBannersQuery : IRequest<IReadOnlyList<BannerView>>;

public sealed record GetBannerQuery(Guid Id) : IRequest<BannerView?>;

public sealed record CreateBannerCommand(BannerInput Banner) : IRequest<BannerView?>;

public sealed record UpdateBannerCommand(Guid Id, BannerInput Banner) : IRequest<BannerView?>;

public sealed record DeleteBannerCommand(Guid Id) : IRequest<bool>;

public sealed record SectionInput(
    string Type,
    string? TitleAr,
    string? TitleEn,
    string? SeeAllLink,
    string Config,
    int SortOrder,
    bool IsVisible,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt);

public sealed record SectionView(Guid Id, SectionInput Section);

public sealed record AdminHomeSectionsQuery : IRequest<IReadOnlyList<SectionView>>;

public sealed record CreateSectionCommand(SectionInput Section) : IRequest<SectionView?>;

public sealed record UpdateSectionCommand(Guid Id, SectionInput Section) : IRequest<SectionView?>;

public sealed record DeleteSectionCommand(Guid Id) : IRequest<bool>;

public sealed record ReorderSectionsCommand(IReadOnlyList<Guid> Ids) : IRequest<bool>;

public sealed record PublishHomeCommand : IRequest<bool>;

public sealed record MenuItemView(Guid Id, Guid? ParentId, string LabelAr, string? LabelEn, string LinkType, string? LinkTarget, int SortOrder, bool IsActive, IReadOnlyList<MenuItemView> Children);

public sealed record GetMenuQuery(string Code) : IRequest<IReadOnlyList<MenuItemView>>;

public sealed record SaveMenuCommand(string Code, IReadOnlyList<MenuItemInput> Items) : IRequest<bool>;

public sealed record MenuItemInput(Guid? Id, Guid? ParentId, string LabelAr, string? LabelEn, string LinkType, string? LinkTarget, int SortOrder, bool IsActive);

public static class ContentWire
{
    /// <summary>The enum names the API contract uses: snake_case, case-insensitive on the way back in.</summary>
    public static string ToWire(this BannerToken token) => token switch
    {
        BannerToken.AccentSoft => "accent_soft",
        BannerToken.SuccessSoft => "success_soft",
        BannerToken.WarningSoft => "warning_soft",
        BannerToken.DangerSoft => "danger_soft",
        BannerToken.NeutralSoft => "neutral_soft",
        BannerToken.GradientWarm => "gradient_warm",
        BannerToken.GradientCool => "gradient_cool",
        _ => "brand_soft"
    };

    public static string ToWire(this BannerPlacement placement) => placement switch
    {
        BannerPlacement.PromoRow => "promo_row",
        BannerPlacement.Campaign => "campaign",
        _ => "hero"
    };

    public static string ToWire(this LinkType link) => link switch
    {
        LinkType.Product => "product",
        LinkType.Category => "category",
        LinkType.Brand => "brand",
        LinkType.Page => "page",
        LinkType.Url => "url",
        _ => "none"
    };

    public static string ToWire(this SectionType type) => type switch
    {
        SectionType.PromoBannerRow => "promo_banner_row",
        SectionType.ProductCarousel => "product_carousel",
        SectionType.CategoryStrip => "category_strip",
        SectionType.BrandStrip => "brand_strip",
        SectionType.CampaignBanner => "campaign_banner",
        SectionType.Html => "html",
        _ => "hero_slider"
    };

    public static BannerToken ParseToken(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "accent_soft" => BannerToken.AccentSoft,
        "success_soft" => BannerToken.SuccessSoft,
        "warning_soft" => BannerToken.WarningSoft,
        "danger_soft" => BannerToken.DangerSoft,
        "neutral_soft" => BannerToken.NeutralSoft,
        "gradient_warm" => BannerToken.GradientWarm,
        "gradient_cool" => BannerToken.GradientCool,
        _ => BannerToken.BrandSoft
    };

    public static BannerPlacement ParsePlacement(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "promo_row" => BannerPlacement.PromoRow,
        "campaign" => BannerPlacement.Campaign,
        _ => BannerPlacement.Hero
    };

    public static LinkType ParseLink(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "product" => LinkType.Product,
        "category" => LinkType.Category,
        "brand" => LinkType.Brand,
        "page" => LinkType.Page,
        "url" => LinkType.Url,
        _ => LinkType.None
    };

    public static SectionType ParseSection(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "promo_banner_row" => SectionType.PromoBannerRow,
        "product_carousel" => SectionType.ProductCarousel,
        "category_strip" => SectionType.CategoryStrip,
        "brand_strip" => SectionType.BrandStrip,
        "campaign_banner" => SectionType.CampaignBanner,
        "html" => SectionType.Html,
        _ => SectionType.HeroSlider
    };

    public static BannerInput ToInput(this Banner banner) => new(
        banner.TitleAr,
        banner.TitleEn,
        banner.SubtitleAr,
        banner.SubtitleEn,
        banner.ButtonTextAr,
        banner.ButtonTextEn,
        banner.ImageDesktopUrl,
        banner.ImageMobileUrl,
        banner.BgToken.ToWire(),
        banner.BadgeTextAr,
        banner.BadgeTextEn,
        banner.BadgeToken.ToWire(),
        banner.Placement.ToWire(),
        banner.LinkType.ToWire(),
        banner.LinkTarget,
        banner.SortOrder,
        banner.StartsAt,
        banner.EndsAt,
        banner.IsActive);

    public static void Apply(this Banner banner, BannerInput input)
    {
        banner.TitleAr = input.TitleAr;
        banner.TitleEn = input.TitleEn;
        banner.SubtitleAr = input.SubtitleAr;
        banner.SubtitleEn = input.SubtitleEn;
        banner.ButtonTextAr = input.ButtonTextAr;
        banner.ButtonTextEn = input.ButtonTextEn;
        banner.ImageDesktopUrl = input.ImageDesktopUrl;
        banner.ImageMobileUrl = input.ImageMobileUrl;
        banner.BgToken = ParseToken(input.BgToken);
        banner.BadgeTextAr = input.BadgeTextAr;
        banner.BadgeTextEn = input.BadgeTextEn;
        banner.BadgeToken = ParseToken(input.BadgeToken);
        banner.Placement = ParsePlacement(input.Placement);
        banner.LinkType = ParseLink(input.LinkType);
        banner.LinkTarget = input.LinkTarget;
        banner.SortOrder = input.SortOrder;
        banner.StartsAt = input.StartsAt;
        banner.EndsAt = input.EndsAt;
        banner.IsActive = input.IsActive;
    }

    public static HomeBannerView ToView(this Banner banner) => new(
        banner.Id,
        banner.TitleAr,
        banner.SubtitleAr,
        banner.ButtonTextAr,
        banner.ImageDesktopUrl,
        banner.ImageMobileUrl,
        banner.BgToken.ToWire(),
        banner.BadgeTextAr,
        banner.BadgeToken.ToWire(),
        banner.LinkType.ToWire(),
        banner.LinkTarget);
}
