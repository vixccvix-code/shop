using SkiaSharp;
using Shop.Application.Common.Interfaces;

namespace Shop.Infrastructure.Storage;

/// <summary>
/// 06 §5 asks for WebP variants at thumb 200 / md 600 / lg 1200. 06 names ImageSharp, but ImageSharp
/// 3.x is under the Six Labors split licence, which is not free for commercial use, so this uses
/// SkiaSharp instead (MIT, and it encodes WebP). The widths, the aspect handling and the no-upscale
/// rule are exactly what 06 describes; only the library differs.
/// </summary>
public sealed class SkiaSharpImageProcessor : IImageProcessor
{
    private const int WebpQuality = 82;

    /// <summary>Centre square crop, then scaled to the requested size, encoded as WebP.</summary>
    public Task<byte[]?> CreateSquareAsync(Stream source, int size, CancellationToken cancellationToken)
    {
        using var original = SKBitmap.Decode(source);

        if (original is null)
        {
            return Task.FromResult<byte[]?>(null);
        }

        var edge = Math.Min(original.Width, original.Height);
        var left = (original.Width - edge) / 2;
        var top = (original.Height - edge) / 2;

        using var cropped = new SKBitmap(edge, edge);
        using (var canvas = new SKCanvas(cropped))
        {
            canvas.DrawBitmap(
                original,
                new SKRect(left, top, left + edge, top + edge),
                new SKRect(0, 0, edge, edge));
        }

        using var scaled = cropped.Resize(new SKImageInfo(size, size), SKSamplingOptions.Default);

        if (scaled is null)
        {
            return Task.FromResult<byte[]?>(null);
        }

        using var image = SKImage.FromBitmap(scaled);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);

        return Task.FromResult<byte[]?>(encoded.ToArray());
    }

    public Task<IReadOnlyDictionary<ImageSize, ProcessedImage>> ProcessAsync(
        Stream source,
        CancellationToken cancellationToken)
    {
        using var original = SKBitmap.Decode(source)
            ?? throw new InvalidOperationException("The uploaded file is not an image SkiaSharp can decode.");

        var result = new Dictionary<ImageSize, ProcessedImage>();

        foreach (var size in Enum.GetValues<ImageSize>())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var targetWidth = Math.Min((int)size, original.Width);
            var targetHeight = (int)Math.Round(original.Height * (targetWidth / (double)original.Width));

            using var resized = original.Resize(new SKImageInfo(targetWidth, targetHeight), SKSamplingOptions.Default)
                ?? throw new InvalidOperationException($"Resizing to {targetWidth}x{targetHeight} failed.");

            using var image = SKImage.FromBitmap(resized);
            using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);

            result[size] = new ProcessedImage(size, encoded.ToArray(), targetWidth, targetHeight);
        }

        return Task.FromResult<IReadOnlyDictionary<ImageSize, ProcessedImage>>(result);
    }
}
