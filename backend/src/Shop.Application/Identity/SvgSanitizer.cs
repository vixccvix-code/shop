using System.Text;
using System.Xml.Linq;

namespace Shop.Application.Identity;

/// <summary>
/// 11 §2 says an uploaded SVG must be validated and sanitised: no script, no foreignObject, no event
/// handlers, no external references. This keeps the drawing elements and drops everything that can
/// execute or fetch, which is the difference between a logo and a script running on every storefront
/// page.
/// </summary>
public static class SvgSanitizer
{
    private static readonly HashSet<string> ForbiddenElements = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "foreignObject", "iframe", "object", "embed", "audio", "video", "handler", "set", "animate"
    };

    /// <summary>Returns the cleaned SVG, or null when the input is not a usable SVG document.</summary>
    public static string? Sanitize(string svg)
    {
        XDocument document;

        try
        {
            document = XDocument.Parse(svg);
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }

        var root = document.Root;

        if (root is null || !root.Name.LocalName.Equals("svg", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        foreach (var element in root.DescendantsAndSelf().ToList())
        {
            if (ForbiddenElements.Contains(element.Name.LocalName))
            {
                element.Remove();
                continue;
            }

            foreach (var attribute in element.Attributes().ToList())
            {
                var name = attribute.Name.LocalName;

                if (name.StartsWith("on", StringComparison.OrdinalIgnoreCase))
                {
                    attribute.Remove();
                    continue;
                }

                if ((name.Equals("href", StringComparison.OrdinalIgnoreCase) || name.Equals("src", StringComparison.OrdinalIgnoreCase))
                    && !attribute.Value.TrimStart().StartsWith('#')
                    && !attribute.Value.TrimStart().StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    // An external reference is a fetch, and a javascript: one is worse.
                    attribute.Remove();
                }
            }
        }

        var builder = new StringBuilder();
        document.Save(new System.IO.StringWriter(builder), SaveOptions.DisableFormatting);

        return builder.ToString();
    }
}
