using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// Stores the three WebP variants and records the row 07 describes: url holds the large file and
/// thumb_url the thumbnail, while md is found by name through <see cref="ProductImagePaths"/>.
/// </summary>
public sealed class AddProductImageCommandHandler(
    IProductRepository products,
    IFileStorage storage,
    IImageProcessor images)
    : IRequestHandler<AddProductImageCommand, AddProductImageResult>
{
    public async Task<AddProductImageResult> Handle(AddProductImageCommand request, CancellationToken cancellationToken)
    {
        var product = await products.FindAsync(request.ProductId, cancellationToken);

        if (product is null)
        {
            return AddProductImageResult.Rejected("product.not_found");
        }

        IReadOnlyDictionary<ImageSize, ProcessedImage> variants;

        try
        {
            variants = await images.ProcessAsync(request.Content, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            return AddProductImageResult.Rejected("image.invalid");
        }

        var now = DateTimeOffset.UtcNow;
        var storedBaseName = $"products/{now:yyyy}/{now:MM}/{Guid.NewGuid():N}";
        var urls = new Dictionary<ImageSize, string>();

        foreach (var (size, path) in ProductImagePaths.For(storedBaseName))
        {
            using var variant = new MemoryStream(variants[size].Content);
            urls[size] = await storage.SaveAsync(path, variant, cancellationToken);
        }

        var image = new ProductImage
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Url = urls[ImageSize.Lg],
            ThumbUrl = urls[ImageSize.Thumb],
            AltAr = request.AltAr,
            AltEn = request.AltEn,
            SortOrder = await products.NextImageSortOrderAsync(product.Id, cancellationToken),
            IsMain = !await products.HasImagesAsync(product.Id, cancellationToken)
        };

        await products.AddImageAsync(image, cancellationToken);
        await products.SaveChangesAsync(cancellationToken);

        return AddProductImageResult.Added(image.Id, image.Url, image.ThumbUrl!);
    }
}
