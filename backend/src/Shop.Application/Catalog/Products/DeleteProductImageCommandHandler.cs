using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// Removes the row and all three files. The row only stores two of the three URLs, so the files are
/// found through <see cref="ProductImagePaths"/>: delete that leaves md behind would be a silent leak.
/// </summary>
public sealed class DeleteProductImageCommandHandler(IProductRepository products, IFileStorage storage)
    : IRequestHandler<DeleteProductImageCommand, DeleteProductImageResult>
{
    public async Task<DeleteProductImageResult> Handle(DeleteProductImageCommand request, CancellationToken cancellationToken)
    {
        var image = await products.FindImageAsync(request.ProductId, request.ImageId, cancellationToken);

        if (image is null)
        {
            return DeleteProductImageResult.Rejected("image.not_found");
        }

        var storedPath = storage.PathFromUrl(image.Url);
        var baseName = ProductImagePaths.BaseNameOf(storedPath);

        if (baseName is not null)
        {
            foreach (var path in ProductImagePaths.For(baseName).Values)
            {
                await storage.DeleteAsync(path, cancellationToken);
            }
        }
        else
        {
            // A URL that does not follow the convention can still be deleted on its own.
            if (storedPath is not null)
            {
                await storage.DeleteAsync(storedPath, cancellationToken);
            }

            var thumbPath = storage.PathFromUrl(image.ThumbUrl);

            if (thumbPath is not null)
            {
                await storage.DeleteAsync(thumbPath, cancellationToken);
            }
        }

        products.RemoveImage(image);
        await products.SaveChangesAsync(cancellationToken);

        return DeleteProductImageResult.Done();
    }
}
