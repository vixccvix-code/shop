using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: POST /admin/products/{id}/images (multipart).</summary>
public sealed record AddProductImageCommand(
    Guid ProductId,
    Stream Content,
    string? AltAr = null,
    string? AltEn = null) : IRequest<AddProductImageResult>;

public sealed record AddProductImageResult(Guid? ImageId, string? Url, string? ThumbUrl, string? ErrorCode)
{
    public static AddProductImageResult Added(Guid imageId, string url, string thumbUrl) =>
        new(imageId, url, thumbUrl, null);

    public static AddProductImageResult Rejected(string errorCode) => new(null, null, null, errorCode);
}
