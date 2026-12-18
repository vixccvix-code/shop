using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

public sealed class ReorderProductImagesCommandHandler(IProductRepository products)
    : IRequestHandler<ReorderProductImagesCommand, bool>
{
    public async Task<bool> Handle(ReorderProductImagesCommand request, CancellationToken cancellationToken)
    {
        var images = await products.ImagesAsync(request.ProductId, cancellationToken);

        if (images.Count == 0)
        {
            return false;
        }

        // Only ids that belong to this product are accepted, so a reorder cannot reach across products.
        if (request.ImageIds.Any(id => images.All(image => image.Id != id)))
        {
            return false;
        }

        for (var position = 0; position < request.ImageIds.Count; position++)
        {
            var image = images.First(candidate => candidate.Id == request.ImageIds[position]);
            image.SortOrder = position;
        }

        await products.SaveChangesAsync(cancellationToken);

        return true;
    }
}

public sealed class SetMainProductImageCommandHandler(IProductRepository products)
    : IRequestHandler<SetMainProductImageCommand, bool>
{
    public async Task<bool> Handle(SetMainProductImageCommand request, CancellationToken cancellationToken)
    {
        var images = await products.ImagesAsync(request.ProductId, cancellationToken);
        var target = images.FirstOrDefault(image => image.Id == request.ImageId);

        if (target is null)
        {
            return false;
        }

        // Exactly one main image: the star moves rather than accumulating.
        foreach (var image in images)
        {
            image.IsMain = image.Id == target.Id;
        }

        await products.SaveChangesAsync(cancellationToken);

        return true;
    }
}
