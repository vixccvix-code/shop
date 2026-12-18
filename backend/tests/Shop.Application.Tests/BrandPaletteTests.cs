using Shop.Application.Identity;

namespace Shop.Application.Tests;

/// <summary>
/// 11 §4.1 and §4.2 with the fixed vectors T114 names: #1F57BE passes every rule, #FFEB3B fails R1 and
/// R2 and yields a suggestion that itself passes, and #808080 is stable against the snapshot below.
/// </summary>
public sealed class BrandPaletteTests
{
    [Fact]
    public void Mixing_halfway_between_black_and_white_is_grey()
    {
        Assert.Equal("#808080", BrandPalette.Mix(BrandPalette.Black, BrandPalette.White, 0.5));
    }

    [Fact]
    public void The_anchor_is_brand_600_and_the_scale_matches_the_spec_table()
    {
        var scale = BrandPalette.Derive("#1F57BE");

        Assert.Equal("#1F57BE", scale[600]);
        Assert.Equal("#EDF2FA", scale[50]);
        Assert.Equal("#CEDAF1", scale[100]);
        Assert.Equal("#A1B8E4", scale[200]);
        Assert.Equal("#7D9ED9", scale[300]);
        Assert.Equal("#5983CF", scale[400]);
        Assert.Equal("#3A6BC6", scale[500]);
        Assert.Equal("#1B4DA7", scale[700]);
        Assert.Equal("#184290", scale[800]);
        Assert.Equal("#133472", scale[900]);
    }

    [Fact]
    public void The_default_brand_colour_passes_every_rule()
    {
        var report = ContrastChecker.Check("#1F57BE");

        Assert.True(report.Pass);
        Assert.All(report.Rules, rule => Assert.True(rule.Passed, $"{rule.Id} failed at {rule.Actual}"));
        Assert.Null(report.SuggestedBrandColor);
    }

    [Fact]
    public void A_yellow_that_fails_contrast_comes_back_with_a_suggestion_that_passes()
    {
        var report = ContrastChecker.Check("#FFEB3B");

        Assert.False(report.Pass);
        Assert.False(report.Rules.Single(rule => rule.Id == "R1").Passed);
        Assert.False(report.Rules.Single(rule => rule.Id == "R2").Passed);

        Assert.NotNull(report.SuggestedBrandColor);
        Assert.True(ContrastChecker.Check(report.SuggestedBrandColor!).Pass, "the suggestion must pass the gate it was made for");
    }

    [Fact]
    public void Grey_is_stable_and_matches_the_snapshot()
    {
        var first = ContrastChecker.Check("#808080");
        var second = ContrastChecker.Check("#808080");

        Assert.Equal(
            BrandPalette.Derive("#808080").OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"),
            BrandPalette.Derive("#808080").OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"));

        Assert.Equal("#F5F5F5", BrandPalette.Derive("#808080")[50]);
        Assert.Equal("#4D4D4D", BrandPalette.Derive("#808080")[900]);
        Assert.Equal(first.SuggestedBrandColor, second.SuggestedBrandColor);
        Assert.Equal("#767676", first.SuggestedBrandColor);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#FFF")]
    [InlineData("#GGGGGG")]
    [InlineData("")]
    public void A_colour_that_is_not_RRGGBB_is_refused(string value)
    {
        Assert.False(BrandPalette.IsValid(value));
        Assert.Throws<ArgumentException>(() => BrandPalette.Derive(value));
    }

    [Fact]
    public void The_contrast_ratio_matches_the_wcag_reference_points()
    {
        // Black on white is 21:1 and a colour against itself is 1:1.
        Assert.Equal(21.0, ContrastChecker.Ratio("#000000", "#FFFFFF"));
        Assert.Equal(1.0, ContrastChecker.Ratio("#1F57BE", "#1F57BE"));
    }
}
