namespace Shop.Application.Identity;

public sealed record ContrastRule(string Id, string Description, string Foreground, string Background, double Required, double Actual)
{
    public bool Passed => Actual >= Required;
}

public sealed record ContrastReport(bool Pass, IReadOnlyList<ContrastRule> Rules, string? SuggestedBrandColor);

/// <summary>
/// 11 §4.2: the gate every brand colour passes before it can be saved. Five rules, each with its own
/// threshold, and a rejection that carries the failing rules with their real ratios so the admin screen
/// can show them rather than just refusing.
/// </summary>
public static class ContrastChecker
{
    public const string DarkSurface = "#0F172A";

    public static ContrastReport Check(string brandColor)
    {
        var scale = BrandPalette.Derive(brandColor);

        var rules = new List<ContrastRule>
        {
            Rule("R1", "Primary button text on the brand colour", BrandPalette.White, scale[600], 4.5),
            Rule("R2", "Brand text or link on white", scale[600], BrandPalette.White, 4.5),
            Rule("R3", "Active admin sidebar item", scale[700], scale[50], 4.5),
            Rule("R4", "Focus ring on white", scale[500], BrandPalette.White, 3.0),
            Rule("R5", "Brand in dark mode", scale[400], DarkSurface, 4.5)
        };

        if (rules.All(rule => rule.Passed))
        {
            return new ContrastReport(true, rules, null);
        }

        return new ContrastReport(false, rules, Suggest(brandColor));
    }

    /// <summary>WCAG 2.1 relative luminance and contrast ratio.</summary>
    public static double Ratio(string foreground, string background)
    {
        var lighter = Math.Max(Luminance(foreground), Luminance(background));
        var darker = Math.Min(Luminance(foreground), Luminance(background));

        return Math.Round((lighter + 0.05) / (darker + 0.05), 2);
    }

    public static double Luminance(string color)
    {
        var (r, g, b) = BrandPalette.Parse(color);

        return 0.2126 * Channel(r) + 0.7152 * Channel(g) + 0.0722 * Channel(b);

        static double Channel(int value)
        {
            var normalized = value / 255.0;

            return normalized <= 0.03928
                ? normalized / 12.92
                : Math.Pow((normalized + 0.055) / 1.055, 2.4);
        }
    }

    /// <summary>
    /// 11 §4.2's suggestion: step the HSL lightness by 1% in the direction that improves the failing
    /// rules, and take the first step that passes all five. Deterministic and bounded at 100 attempts;
    /// if nothing passes, the rejection stands without a suggestion.
    /// </summary>
    public static string? Suggest(string brandColor)
    {
        var scale = BrandPalette.Derive(brandColor);
        var failsOnLightBackground = !Rule("R1", "", BrandPalette.White, scale[600], 4.5).Passed
            || !Rule("R2", "", scale[600], BrandPalette.White, 4.5).Passed
            || !Rule("R3", "", scale[700], scale[50], 4.5).Passed
            || !Rule("R4", "", scale[500], BrandPalette.White, 3.0).Passed;

        // Darkening fixes a colour that is too light for white surfaces; lightening is what fixes a
        // colour that is too dark for the dark-mode rule.
        var direction = failsOnLightBackground ? -1 : 1;
        var (hue, saturation, lightness) = ToHsl(brandColor);

        for (var step = 1; step <= 100; step++)
        {
            var candidate = FromHsl(hue, saturation, Math.Clamp(lightness + direction * step, 0, 100));

            if (Passes(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool Passes(string color)
    {
        var scale = BrandPalette.Derive(color);

        return Rule("R1", "", BrandPalette.White, scale[600], 4.5).Passed
            && Rule("R2", "", scale[600], BrandPalette.White, 4.5).Passed
            && Rule("R3", "", scale[700], scale[50], 4.5).Passed
            && Rule("R4", "", scale[500], BrandPalette.White, 3.0).Passed
            && Rule("R5", "", scale[400], DarkSurface, 4.5).Passed;
    }

    private static ContrastRule Rule(string id, string description, string foreground, string background, double required) =>
        new(id, description, foreground, background, required, Ratio(foreground, background));

    public static (double H, double S, double L) ToHsl(string color)
    {
        var (r, g, b) = BrandPalette.Parse(color);
        var rf = r / 255.0;
        var gf = g / 255.0;
        var bf = b / 255.0;

        var max = Math.Max(rf, Math.Max(gf, bf));
        var min = Math.Min(rf, Math.Min(gf, bf));
        var lightness = (max + min) / 2;

        if (Math.Abs(max - min) < double.Epsilon)
        {
            return (0, 0, lightness * 100);
        }

        var delta = max - min;
        var saturation = lightness > 0.5 ? delta / (2 - max - min) : delta / (max + min);

        var hue = max switch
        {
            _ when Math.Abs(max - rf) < double.Epsilon => ((gf - bf) / delta + (gf < bf ? 6 : 0)) * 60,
            _ when Math.Abs(max - gf) < double.Epsilon => ((bf - rf) / delta + 2) * 60,
            _ => ((rf - gf) / delta + 4) * 60
        };

        return (hue, saturation * 100, lightness * 100);
    }

    public static string FromHsl(double hue, double saturation, double lightness)
    {
        var h = ((hue % 360) + 360) % 360;
        var s = Math.Clamp(saturation, 0, 100) / 100;
        var l = Math.Clamp(lightness, 0, 100) / 100;

        var c = (1 - Math.Abs(2 * l - 1)) * s;
        var x = c * (1 - Math.Abs((h / 60) % 2 - 1));
        var m = l - c / 2;

        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0.0),
            < 120 => (x, c, 0.0),
            < 180 => (0.0, c, x),
            < 240 => (0.0, x, c),
            < 300 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };

        return BrandPalette.Format(
            (int)Math.Round((r + m) * 255, MidpointRounding.AwayFromZero),
            (int)Math.Round((g + m) * 255, MidpointRounding.AwayFromZero),
            (int)Math.Round((b + m) * 255, MidpointRounding.AwayFromZero));
    }
}
