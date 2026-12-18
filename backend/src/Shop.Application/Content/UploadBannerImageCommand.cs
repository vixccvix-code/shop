using MediatR;

namespace Shop.Application.Content;

/// <summary>08 line 128: POST /admin/banners/upload with the desktop and the mobile image.</summary>
public sealed record UploadBannerImageCommand(Stream Desktop, string DesktopFileName, long DesktopSize, Stream? Mobile, string? MobileFileName, long MobileSize)
    : IRequest<BannerUploadResult?>;

public sealed record BannerUploadResult(string ImageDesktopUrl, string? ImageMobileUrl);
