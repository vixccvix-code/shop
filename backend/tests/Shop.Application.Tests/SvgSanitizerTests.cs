using Shop.Application.Identity;

namespace Shop.Application.Tests;

/// <summary>11 §2: an uploaded SVG is validated and sanitised before it is ever served.</summary>
public sealed class SvgSanitizerTests
{
    [Fact]
    public void A_plain_logo_survives_intact()
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><rect width=\"10\" height=\"10\" fill=\"#1F57BE\"/></svg>";

        var sanitized = SvgSanitizer.Sanitize(svg);

        Assert.NotNull(sanitized);
        Assert.Contains("<rect", sanitized);
        Assert.Contains("#1F57BE", sanitized);
    }

    [Fact]
    public void A_script_element_is_removed()
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert('x')</script><rect width=\"4\" height=\"4\"/></svg>";

        var sanitized = SvgSanitizer.Sanitize(svg);

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("script", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alert", sanitized);
        Assert.Contains("<rect", sanitized);
    }

    [Fact]
    public void An_event_handler_attribute_is_removed()
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><rect width=\"4\" height=\"4\" onload=\"steal()\"/></svg>";

        var sanitized = SvgSanitizer.Sanitize(svg);

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("onload", sanitized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("steal", sanitized);
    }

    [Fact]
    public void A_foreign_object_is_removed()
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><foreignObject><body xmlns=\"http://www.w3.org/1999/xhtml\">hi</body></foreignObject></svg>";

        var sanitized = SvgSanitizer.Sanitize(svg);

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("foreignObject", sanitized, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void An_external_href_is_removed_but_an_internal_one_is_kept()
    {
        const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><use href=\"https://evil.example/x.svg#a\"/><use href=\"#local\"/></svg>";

        var sanitized = SvgSanitizer.Sanitize(svg);

        Assert.NotNull(sanitized);
        Assert.DoesNotContain("evil.example", sanitized);
        Assert.Contains("#local", sanitized);
    }

    [Fact]
    public void Something_that_is_not_an_svg_is_refused()
    {
        Assert.Null(SvgSanitizer.Sanitize("not xml at all"));
        Assert.Null(SvgSanitizer.Sanitize("<html><body>hi</body></html>"));
    }
}
