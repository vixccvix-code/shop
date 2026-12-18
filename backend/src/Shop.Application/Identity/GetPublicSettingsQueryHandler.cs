using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Identity;

public sealed class GetPublicSettingsQueryHandler(IStoreIdentityStore store, ISettingsCache cache)
    : IRequestHandler<GetPublicSettingsQuery, PublicSettings>
{
    public async Task<PublicSettings> Handle(GetPublicSettingsQuery request, CancellationToken cancellationToken)
    {
        if (cache.TryGet<PublicSettings>(out var cached) && cached is not null)
        {
            return cached;
        }

        var identity = await store.GetAsync(cancellationToken);
        var settings = new PublicSettings(ToPublic(identity));

        cache.Set(settings);

        return settings;
    }

    /// <summary>The scale is derived here and sent ready-made, because 11 forbids repeating the algorithm in TypeScript.</summary>
    internal static PublicIdentity ToPublic(Domain.System.StoreIdentity identity) => new(
        string.IsNullOrWhiteSpace(identity.StoreNameEn) ? identity.StoreNameAr : identity.StoreNameEn!,
        identity.LogoUrl,
        identity.LogoSquareUrl,
        identity.FaviconUrl,
        identity.BrandColor,
        BrandPalette.Derive(identity.BrandColor),
        identity.FontFamily.ToWire());
}

public sealed class GetAdminSettingsQueryHandler(IStoreIdentityStore store)
    : IRequestHandler<GetAdminSettingsQuery, AdminSettings>
{
    public async Task<AdminSettings> Handle(GetAdminSettingsQuery request, CancellationToken cancellationToken)
    {
        var identity = await store.GetAsync(cancellationToken);

        return new AdminSettings(new AdminIdentity(
            identity.StoreNameAr,
            identity.StoreNameEn,
            identity.LogoUrl,
            identity.LogoSquareUrl,
            identity.FaviconUrl,
            identity.BrandColor,
            BrandPalette.Derive(identity.BrandColor),
            identity.FontFamily.ToWire(),
            identity.UpdatedAt));
    }
}
