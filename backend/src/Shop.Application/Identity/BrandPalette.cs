using System.Globalization;

namespace Shop.Application.Identity;

/// <summary>
/// 11 §4.1: the brand scale derived from one colour by fixed mixing, not by eye, so the result is
/// deterministic and testable. brand-600 is the anchor (the admin's colour) and every other step is a
/// mix with black or white by the ratio the table gives.
/// </summary>
public static class BrandPalette
{
    public const string White = "#FFFFFF";
    public const string Black = "#000000";

    /// <summary>The 11 §4.1 table: token → (target colour, ratio).</summary>
    private static readonly (int Step, string Target, double Ratio)[] Steps =
    [
        (50, White, 0.92),
        (100, White, 0.78),
        (200, White, 0.58),
        (300, White, 0.42),
        (400, White, 0.26),
        (500, White, 0.12),
        (700, Black, 0.12),
        (800, Black, 0.24),
        (900, Black, 0.40)
    ];

    /// <summary>Returns the nine derived steps plus brand-600 itself, keyed by step number.</summary>
    public static IReadOnlyDictionary<int, string> Derive(string brandColor)
    {
        if (!IsValid(brandColor))
        {
            throw new ArgumentException($"'{brandColor}' is not a #RRGGBB colour.", nameof(brandColor));
        }

        var anchor = brandColor.ToUpperInvariant();
        var scale = new Dictionary<int, string> { [600] = anchor };

        foreach (var (step, target, ratio) in Steps)
        {
            scale[step] = Mix(anchor, target, ratio);
        }

        return scale;
    }

    /// <summary>mix(c, target, t) = round(c_channel * (1 - t) + target_channel * t), per channel.</summary>
    public static string Mix(string color, string target, double ratio)
    {
        var (r, g, b) = Parse(color);
        var (tr, tg, tb) = Parse(target);

        return Format(
            (int)Math.Round(r * (1 - ratio) + tr * ratio, MidpointRounding.AwayFromZero),
            (int)Math.Round(g * (1 - ratio) + tg * ratio, MidpointRounding.AwayFromZero),
            (int)Math.Round(b * (1 - ratio) + tb * ratio, MidpointRounding.AwayFromZero));
    }

    public static bool IsValid(string? color) =>
        !string.IsNullOrWhiteSpace(color)
        && color.Length == 7
        && color[0] == '#'
        && color[1..].All(Uri.IsHexDigit);

    public static (int R, int G, int B) Parse(string color) => (
        int.Parse(color[1..3], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(color[3..5], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        int.Parse(color[5..7], NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    public static string Format(int r, int g, int b) =>
        $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";
}
