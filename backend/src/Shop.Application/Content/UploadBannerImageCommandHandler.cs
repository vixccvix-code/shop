using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Content;

/// <summary>
/// The two images a banner needs. 04 §2.1 draws the hero at 3:1 on desktop and the mobile crop separately,
/// so both are stored as they arrive and the admin screen previews each at its own ratio.
/// </summary>
public sealed class UploadBannerImageCommandHandler(IFileStorage storage) : IRequestHandler<UploadBannerImageCommand, BannerUploadResult?>
{
    private const long Limit = 2 * 1024 * 1024;

    private static readonly string[] Allowed = [".png", ".webp", ".jpg", ".jpeg"];

    public async Task<BannerUploadResult?> Handle(UploadBannerImageCommand request, CancellationToken cancellationToken)
    {
        var desktopExtension = Path.GetExtension(request.DesktopFileName).ToLowerInvariant();

        if (!Allowed.Contains(desktopExtension) || request.DesktopSize is 0 or > Limit)
        {
            return null;
        }

        var stamp = Guid.NewGuid().ToString("N")[..12];

        using var desktopBuffer = new MemoryStream();
        await request.Desktop.CopyToAsync(desktopBuffer, cancellationToken);
        desktopBuffer.Position = 0;

        var desktopUrl = await storage.SaveAsync($"banners/{stamp}-desktop{desktopExtension}", desktopBuffer, cancellationToken);
        string? mobileUrl = null;

        if (request.Mobile is not null && !string.IsNullOrWhiteSpace(request.MobileFileName))
        {
            var mobileExtension = Path.GetExtension(request.MobileFileName).ToLowerInvariant();

            if (Allowed.Contains(mobileExtension) && request.MobileSize is > 0 and <= Limit)
            {
                using var mobileBuffer = new MemoryStream();
                await request.Mobile.CopyToAsync(mobileBuffer, cancellationToken);
                mobileBuffer.Position = 0;

                mobileUrl = await storage.SaveAsync($"banners/{stamp}-mobile{mobileExtension}", mobileBuffer, cancellationToken);
            }
        }

        return new BannerUploadResult(desktopUrl, mobileUrl);
    }
}
