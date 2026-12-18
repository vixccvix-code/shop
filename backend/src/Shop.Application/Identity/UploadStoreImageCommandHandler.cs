using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.System;

namespace Shop.Application.Identity;

/// <summary>
/// The limits in 11 §2, enforced here rather than trusted from the browser: a logo is at most 512KB and
/// a favicon at most 100KB, both must be a raster image or a sanitised SVG, and a favicon must be square.
/// </summary>
public sealed class UploadStoreImageCommandHandler(
    IStoreIdentityStore store,
    IFileStorage storage,
    IImageProcessor images,
    ISettingsCache cache,
    IAuditLogWriter auditLog,
    ICurrentUser currentUser,
    IStorefrontRevalidator revalidator)
    : IRequestHandler<UploadStoreImageCommand, UploadStoreImageResult>
{
    private const long LogoLimit = 512 * 1024;
    private const long FaviconLimit = 100 * 1024;

    private static readonly string[] AllowedExtensions = [".png", ".webp", ".svg", ".ico", ".jpg", ".jpeg"];

    public async Task<UploadStoreImageResult> Handle(UploadStoreImageCommand request, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(request.FileName).ToLowerInvariant();
        var limit = request.Kind == StoreImageKind.Logo ? LogoLimit : FaviconLimit;
        var rejectionCode = request.Kind == StoreImageKind.Logo ? "identity.logo_invalid" : "identity.favicon_invalid";

        if (!AllowedExtensions.Contains(extension) || request.ByteSize > limit || request.ByteSize == 0)
        {
            return UploadStoreImageResult.Rejected(rejectionCode);
        }

        using var buffer = new MemoryStream();
        await request.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        if (bytes.LongLength > limit)
        {
            return UploadStoreImageResult.Rejected(rejectionCode);
        }

        var stored = new Dictionary<string, byte[]>();
        string? squareBytesKey = null;

        if (extension == ".svg")
        {
            var sanitized = SvgSanitizer.Sanitize(System.Text.Encoding.UTF8.GetString(bytes));

            if (sanitized is null)
            {
                return UploadStoreImageResult.Rejected(rejectionCode);
            }

            stored["main.svg"] = System.Text.Encoding.UTF8.GetBytes(sanitized);
        }
        else
        {
            // A raster logo also produces the square variant 11 uses for OG images and the default favicon.
            try
            {
                var square = await images.CreateSquareAsync(new MemoryStream(bytes), 512, cancellationToken);

                if (square is null)
                {
                    return UploadStoreImageResult.Rejected(rejectionCode);
                }

                stored[$"main{extension}"] = bytes;
                stored["square.webp"] = square;
                squareBytesKey = "square.webp";
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
            {
                return UploadStoreImageResult.Rejected(rejectionCode);
            }
        }

        var folder = request.Kind == StoreImageKind.Logo ? "identity/logo" : "identity/favicon";
        var stamp = Guid.NewGuid().ToString("N")[..12];
        string? mainUrl = null;
        string? squareUrl = null;

        foreach (var (name, content) in stored)
        {
            using var stream = new MemoryStream(content);
            var url = await storage.SaveAsync($"{folder}/{stamp}-{name}", stream, cancellationToken);

            if (name == squareBytesKey)
            {
                squareUrl = url;
            }
            else
            {
                mainUrl = url;
            }
        }

        var identity = await store.GetAsync(cancellationToken);

        if (request.Kind == StoreImageKind.Logo)
        {
            identity.LogoUrl = mainUrl;
            identity.LogoSquareUrl = squareUrl;
        }
        else
        {
            identity.FaviconUrl = mainUrl;
        }

        identity.UpdatedAt = DateTimeOffset.UtcNow;
        await store.UpdateAsync(identity, cancellationToken);

        await auditLog.WriteAsync(
            currentUser.UserId,
            "update",
            "store_identity",
            StoreIdentity.SingletonId.ToString(),
            System.Text.Json.JsonSerializer.Serialize(new { uploaded = request.Kind.ToString(), mainUrl, squareUrl }),
            null,
            cancellationToken);

        cache.Invalidate();
        await revalidator.RevalidateAsync(["settings"], cancellationToken);

        return UploadStoreImageResult.Saved(mainUrl!, squareUrl);
    }
}

public sealed class RemoveStoreLogoCommandHandler(
    IStoreIdentityStore store,
    ISettingsCache cache,
    IAuditLogWriter auditLog,
    ICurrentUser currentUser,
    IStorefrontRevalidator revalidator)
    : IRequestHandler<RemoveStoreLogoCommand, bool>
{
    public async Task<bool> Handle(RemoveStoreLogoCommand request, CancellationToken cancellationToken)
    {
        var identity = await store.GetAsync(cancellationToken);

        identity.LogoUrl = null;
        identity.LogoSquareUrl = null;
        identity.UpdatedAt = DateTimeOffset.UtcNow;

        await store.UpdateAsync(identity, cancellationToken);

        await auditLog.WriteAsync(
            currentUser.UserId,
            "update",
            "store_identity",
            StoreIdentity.SingletonId.ToString(),
            System.Text.Json.JsonSerializer.Serialize(new { logo = (string?)null, note = "logo removed, wordmark restored" }),
            null,
            cancellationToken);

        cache.Invalidate();
        await revalidator.RevalidateAsync(["settings"], cancellationToken);

        return true;
    }
}
