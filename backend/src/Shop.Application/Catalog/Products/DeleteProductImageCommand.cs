using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: DELETE /admin/products/{id}/images/{imageId}.</summary>
public sealed record DeleteProductImageCommand(Guid ProductId, Guid ImageId) : IRequest<DeleteProductImageResult>;

public sealed record DeleteProductImageResult(bool Deleted, string? ErrorCode)
{
    public static DeleteProductImageResult Done() => new(true, null);

    public static DeleteProductImageResult Rejected(string errorCode) => new(false, errorCode);
}
