namespace Shop.Application.Common.Interfaces;

/// <summary>06 §5: every uploaded image becomes thumb 200 / md 600 / lg 1200 in WebP.</summary>
public enum ImageSize
{
    Thumb = 200,
    Md = 600,
    Lg = 1200
}

public sealed record ProcessedImage(ImageSize Size, byte[] Content, int Width, int Height)
{
    public string Extension => "webp";

    public string ContentType => "image/webp";
}

public interface IImageProcessor
{
    /// <summary>
    /// Produces the three variants in WebP. Widths come from <see cref="ImageSize"/>; the height
    /// follows the source aspect ratio. A source narrower than a target width is not enlarged.
    /// </summary>
    Task<IReadOnlyDictionary<ImageSize, ProcessedImage>> ProcessAsync(Stream source, CancellationToken cancellationToken);
}
