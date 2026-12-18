namespace Shop.Domain.Content;

/// <summary>07 line 20: where a banner can appear.</summary>
public enum BannerPlacement
{
    Hero,
    PromoRow,
    Campaign
}

/// <summary>
/// 07 line 27: the only colours a banner may name. BR-8 keeps hex values out of the database, so an admin
/// picks a token and the token's definition decides the colours (11 §8).
/// </summary>
public enum BannerToken
{
    BrandSoft,
    AccentSoft,
    SuccessSoft,
    WarningSoft,
    DangerSoft,
    NeutralSoft,
    GradientWarm,
    GradientCool
}

/// <summary>07 line 21: what a banner, menu item or page link points at.</summary>
public enum LinkType
{
    None,
    Product,
    Category,
    Brand,
    Page,
    Url
}

/// <summary>07 line 22: the section types the homepage builder offers.</summary>
public enum SectionType
{
    HeroSlider,
    PromoBannerRow,
    ProductCarousel,
    CategoryStrip,
    BrandStrip,
    CampaignBanner,
    Html
}
