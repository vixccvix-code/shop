using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.System;

namespace Shop.Application.Identity;

public sealed class UpdateStoreIdentityCommandHandler(
    IStoreIdentityStore store,
    ISettingsCache cache,
    IAuditLogWriter auditLog,
    ICurrentUser currentUser,
    IStorefrontRevalidator revalidator)
    : IRequestHandler<UpdateStoreIdentityCommand, UpdateStoreIdentityResult>
{
    public async Task<UpdateStoreIdentityResult> Handle(UpdateStoreIdentityCommand request, CancellationToken cancellationToken)
    {
        var input = request.Identity;

        if (string.IsNullOrWhiteSpace(input.StoreNameAr))
        {
            return new UpdateStoreIdentityResult(null, "identity.store_name_required", null);
        }

        if (!BrandPalette.IsValid(input.BrandColor))
        {
            return new UpdateStoreIdentityResult(null, "identity.brand_color_format", null);
        }

        var font = StoreFonts.Parse(input.FontFamily);

        if (font is null)
        {
            return new UpdateStoreIdentityResult(null, "identity.font_unknown", null);
        }

        // 11 §4.2: the gate runs before anything is written.
        var report = ContrastChecker.Check(input.BrandColor);

        if (!report.Pass)
        {
            return new UpdateStoreIdentityResult(null, "identity.contrast_failed", report);
        }

        var current = await store.GetAsync(cancellationToken);
        var before = new
        {
            storeNameAr = current.StoreNameAr,
            storeNameEn = current.StoreNameEn,
            brandColor = current.BrandColor,
            fontFamily = current.FontFamily.ToWire()
        };

        current.StoreNameAr = input.StoreNameAr.Trim();
        current.StoreNameEn = string.IsNullOrWhiteSpace(input.StoreNameEn) ? null : input.StoreNameEn.Trim();
        current.BrandColor = input.BrandColor.ToUpperInvariant();
        current.FontFamily = font.Value;
        current.UpdatedAt = DateTimeOffset.UtcNow;

        var saved = await store.UpdateAsync(current, cancellationToken);

        var after = new
        {
            storeNameAr = saved.StoreNameAr,
            storeNameEn = saved.StoreNameEn,
            brandColor = saved.BrandColor,
            fontFamily = saved.FontFamily.ToWire()
        };

        // 11 §3: every change is in audit_logs with the old and the new value, so a rollback is possible.
        await auditLog.WriteAsync(
            currentUser.UserId,
            "update",
            "store_identity",
            StoreIdentity.SingletonId.ToString(),
            System.Text.Json.JsonSerializer.Serialize(new { before, after }),
            null,
            cancellationToken);

        // 11 §5.3: the cache goes and the storefront is told to revalidate, so the change shows in ≤60s.
        cache.Invalidate();
        await revalidator.RevalidateAsync(["settings"], cancellationToken);

        var identity = await store.GetAsync(cancellationToken);

        return new UpdateStoreIdentityResult(
            new AdminIdentity(
                identity.StoreNameAr,
                identity.StoreNameEn,
                identity.LogoUrl,
                identity.LogoSquareUrl,
                identity.FaviconUrl,
                identity.BrandColor,
                BrandPalette.Derive(identity.BrandColor),
                identity.FontFamily.ToWire(),
                identity.UpdatedAt),
            null,
            null);
    }
}

public sealed class PreviewStoreIdentityQueryHandler : IRequestHandler<PreviewStoreIdentityQuery, PreviewStoreIdentityResult>
{
    public Task<PreviewStoreIdentityResult> Handle(PreviewStoreIdentityQuery request, CancellationToken cancellationToken)
    {
        var color = BrandPalette.IsValid(request.Identity.BrandColor) ? request.Identity.BrandColor : StoreIdentity.DefaultBrandColor;

        // The preview runs the same derivation and the same gate as the save, without writing anything.
        return Task.FromResult(new PreviewStoreIdentityResult(ContrastChecker.Check(color), BrandPalette.Derive(color)));
    }
}
