using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// 06 §5 produces three files per upload (thumb 200 / md 600 / lg 1200) but 07's product_images row
/// has only url and thumb_url, so md has no column of its own and is found by name instead. That
/// only stays true if the naming lives in one place: every path, and every lookup back from a URL to
/// its files, goes through here rather than being concatenated at a call site.
/// </summary>
public static class ProductImagePaths
{
    public static string SuffixFor(ImageSize size) => $"-{size.ToString().ToLowerInvariant()}.webp";

    /// <summary>All three paths for one stored base name, e.g. products/2026/01/&lt;guid&gt;.</summary>
    public static IReadOnlyDictionary<ImageSize, string> For(string storedBaseName) =>
        Enum.GetValues<ImageSize>().ToDictionary(size => size, size => storedBaseName + SuffixFor(size));

    /// <summary>
    /// The base name behind any of the three stored paths, so a row that holds the lg or thumb URL can
    /// still find its siblings. Null when the path does not follow the convention.
    /// </summary>
    public static string? BaseNameOf(string? storedPath)
    {
        if (string.IsNullOrWhiteSpace(storedPath))
        {
            return null;
        }

        foreach (var size in Enum.GetValues<ImageSize>())
        {
            var suffix = SuffixFor(size);

            if (storedPath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return storedPath[..^suffix.Length];
            }
        }

        return null;
    }
}
