using MediatR;

namespace Shop.Application.Identity;

public enum StoreImageKind
{
    Logo,
    Favicon
}

/// <summary>11 §6: POST /admin/settings/identity/logo and .../favicon.</summary>
public sealed record UploadStoreImageCommand(StoreImageKind Kind, Stream Content, string FileName, long ByteSize)
    : IRequest<UploadStoreImageResult>;

public sealed record UploadStoreImageResult(string? Url, string? SquareUrl, string? ErrorCode)
{
    public static UploadStoreImageResult Saved(string url, string? squareUrl) => new(url, squareUrl, null);

    public static UploadStoreImageResult Rejected(string errorCode) => new(null, null, errorCode);
}

/// <summary>11 §6: DELETE /admin/settings/identity/logo puts the wordmark back.</summary>
public sealed record RemoveStoreLogoCommand : IRequest<bool>;
