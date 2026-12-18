using SkiaSharp;
using Shop.Application.Common.Interfaces;
using Shop.Infrastructure.Storage;
using Xunit.Abstractions;

namespace Shop.Api.IntegrationTests;

/// <summary>T103: the three WebP variants 06 §5 asks for, and how long making them takes.</summary>
public sealed class ImageProcessingTests(ITestOutputHelper output)
{
    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { Color = SKColors.SteelBlue };
            canvas.DrawRect(0, 0, width, height, paint);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    private static bool IsWebp(byte[] content) =>
        content.Length > 12
        && content[0] == 'R' && content[1] == 'I' && content[2] == 'F' && content[3] == 'F'
        && content[8] == 'W' && content[9] == 'E' && content[10] == 'B' && content[11] == 'P';

    [Fact]
    public async Task A_landscape_image_becomes_three_webp_variants()
    {
        var processor = new SkiaSharpImageProcessor();

        using var source = new MemoryStream(Png(1500, 1000));
        var variants = await processor.ProcessAsync(source, CancellationToken.None);

        Assert.Equal(3, variants.Count);
        Assert.Equal((200, 133), (variants[ImageSize.Thumb].Width, variants[ImageSize.Thumb].Height));
        Assert.Equal((600, 400), (variants[ImageSize.Md].Width, variants[ImageSize.Md].Height));
        Assert.Equal((1200, 800), (variants[ImageSize.Lg].Width, variants[ImageSize.Lg].Height));

        foreach (var variant in variants.Values)
        {
            Assert.True(IsWebp(variant.Content), $"{variant.Size} is not WebP.");
            Assert.Equal("image/webp", variant.ContentType);
        }
    }

    [Fact]
    public async Task A_small_image_is_not_enlarged()
    {
        var processor = new SkiaSharpImageProcessor();

        using var source = new MemoryStream(Png(150, 100));
        var variants = await processor.ProcessAsync(source, CancellationToken.None);

        Assert.All(variants.Values, variant => Assert.Equal(150, variant.Width));
    }

    [Fact]
    public async Task Processing_a_large_photo_is_quick_enough_to_do_inside_the_request()
    {
        var processor = new SkiaSharpImageProcessor();
        var bytes = Png(3000, 2000);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var source = new MemoryStream(bytes);
        await processor.ProcessAsync(source, CancellationToken.None);
        stopwatch.Stop();

        output.WriteLine($"3000x2000 PNG -> thumb/md/lg WebP took {stopwatch.ElapsedMilliseconds} ms");
        Assert.True(stopwatch.ElapsedMilliseconds < 5000, $"Processing took {stopwatch.ElapsedMilliseconds} ms.");
    }

    [Fact]
    public async Task Something_that_is_not_an_image_is_refused()
    {
        var processor = new SkiaSharpImageProcessor();
        using var source = new MemoryStream("this is not a photo"u8.ToArray());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => processor.ProcessAsync(source, CancellationToken.None));
    }
}
