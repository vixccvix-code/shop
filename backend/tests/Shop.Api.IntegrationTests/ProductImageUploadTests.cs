using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shop.Application.Catalog.Products;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;
using Shop.Domain.Common;
using Shop.Infrastructure.Persistence;
using Shop.Infrastructure.Storage;
using SkiaSharp;

namespace Shop.Api.IntegrationTests;

/// <summary>
/// T103's upload path end to end against a real database and a real directory: three WebP files per
/// image, the row 07 describes, and a delete that leaves the disk clean.
/// </summary>
public sealed class ProductImageUploadTests : IAsyncLifetime
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"shop-uploads-{Guid.NewGuid():N}");
    private readonly Guid _productId = Guid.NewGuid();
    private readonly List<Guid> _imageIds = [];

    private LocalFileStorage Storage() =>
        new(Options.Create(new StorageOptions { LocalRoot = _root, PublicBaseUrl = "/uploads" }));

    private static ShopDbContext NewContext()
    {
        var builder = new DbContextOptionsBuilder<ShopDbContext>()
            .UseNpgsql(ShopApiFactory.ConnectionString, ShopDbContextFactory.ConfigureNpgsql)
            .UseSnakeCaseNamingConvention();

        return new ShopDbContext(builder.Options);
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            canvas.Clear(SKColors.White);
            using var paint = new SKPaint { Color = SKColors.SeaGreen };
            canvas.DrawRect(0, 0, width, height, paint);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }

    private async Task<AddProductImageResult> UploadAsync(byte[] png)
    {
        var database = NewContext();
        var handler = new AddProductImageCommandHandler(
            new ProductRepository(database),
            Storage(),
            new SkiaSharpImageProcessor());

        using var content = new MemoryStream(png);
        var result = await handler.Handle(new AddProductImageCommand(_productId, content), CancellationToken.None);

        if (result.ImageId is { } imageId)
        {
            _imageIds.Add(imageId);
        }

        return result;
    }

    private string[] FilesOnDisk() =>
        Directory.Exists(_root)
            ? Directory.GetFiles(_root, "*", SearchOption.AllDirectories).Select(Path.GetFileName).OfType<string>().ToArray()
            : [];

    public async Task InitializeAsync()
    {
        await using var database = NewContext();
        var now = DateTimeOffset.UtcNow;

        database.Products.Add(new Product
        {
            Id = _productId,
            Sku = $"t103-{Guid.NewGuid():N}"[..30],
            Slug = $"t103-{Guid.NewGuid():N}"[..30],
            NameAr = "منتج للصور",
            Price = 100m,
            SalePrice = 100m,
            StockQty = 1,
            Status = ProductStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            SearchText = ProductSearchText.Build("منتج للصور", null, null, "t103")
        });

        await database.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using var database = NewContext();
        await database.ProductImages.Where(image => image.ProductId == _productId).ExecuteDeleteAsync();
        await database.Products.Where(product => product.Id == _productId).ExecuteDeleteAsync();

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task An_upload_writes_three_files_and_one_row()
    {
        var result = await UploadAsync(Png(1500, 1000));

        Assert.NotNull(result.ImageId);
        Assert.EndsWith("-lg.webp", result.Url);
        Assert.EndsWith("-thumb.webp", result.ThumbUrl);

        var files = FilesOnDisk();
        Assert.Equal(3, files.Length);
        Assert.Contains(files, file => file.EndsWith("-thumb.webp"));
        Assert.Contains(files, file => file.EndsWith("-md.webp"));
        Assert.Contains(files, file => file.EndsWith("-lg.webp"));

        await using var database = NewContext();
        var image = await database.ProductImages.SingleAsync(row => row.Id == result.ImageId);

        Assert.Equal(_productId, image.ProductId);
        Assert.Equal(result.Url, image.Url);
        Assert.Equal(result.ThumbUrl, image.ThumbUrl);
        Assert.True(image.IsMain);
        Assert.Equal(0, image.SortOrder);
    }

    [Fact]
    public async Task The_md_file_is_reached_by_name_because_no_column_holds_it()
    {
        var result = await UploadAsync(Png(1200, 800));
        var storage = Storage();

        var storedPath = storage.PathFromUrl(result.Url);
        var baseName = ProductImagePaths.BaseNameOf(storedPath);
        var mdPath = ProductImagePaths.For(baseName!)[ImageSize.Md];

        Assert.True(await storage.ExistsAsync(mdPath, CancellationToken.None));
        Assert.EndsWith("-md.webp", mdPath);
    }

    [Fact]
    public async Task A_second_upload_is_not_main_and_comes_after_the_first()
    {
        var first = await UploadAsync(Png(800, 800));
        var second = await UploadAsync(Png(800, 800));

        await using var database = NewContext();
        var secondRow = await database.ProductImages.SingleAsync(row => row.Id == second.ImageId);

        Assert.False(secondRow.IsMain);
        Assert.Equal(1, secondRow.SortOrder);
        Assert.NotEqual(first.Url, second.Url);
    }

    [Fact]
    public async Task Deleting_an_image_removes_the_row_and_all_three_files()
    {
        var result = await UploadAsync(Png(1000, 1000));
        Assert.Equal(3, FilesOnDisk().Length);

        await using var database = NewContext();
        var handler = new DeleteProductImageCommandHandler(new ProductRepository(database), Storage());

        var deleted = await handler.Handle(
            new DeleteProductImageCommand(_productId, result.ImageId!.Value),
            CancellationToken.None);

        Assert.True(deleted.Deleted);

        await using var check = NewContext();
        Assert.False(await check.ProductImages.AnyAsync(row => row.Id == result.ImageId));
        Assert.Empty(FilesOnDisk());
    }

    [Fact]
    public async Task Reordering_and_setting_the_main_image_are_persisted()
    {
        var first = await UploadAsync(Png(900, 900));
        var second = await UploadAsync(Png(900, 900));

        await using var database = NewContext();
        var repository = new ProductRepository(database);

        var reordered = await new ReorderProductImagesCommandHandler(repository).Handle(
            new ReorderProductImagesCommand(_productId, [second.ImageId!.Value, first.ImageId!.Value]),
            CancellationToken.None);

        Assert.True(reordered);

        var mainSet = await new SetMainProductImageCommandHandler(repository).Handle(
            new SetMainProductImageCommand(_productId, second.ImageId!.Value),
            CancellationToken.None);

        Assert.True(mainSet);

        await using var check = NewContext();
        var images = await check.ProductImages.Where(row => row.ProductId == _productId).OrderBy(row => row.SortOrder).ToListAsync();

        Assert.Equal(second.ImageId, images[0].Id);
        Assert.Equal(0, images[0].SortOrder);
        Assert.True(images[0].IsMain);
        // Exactly one main image survives the move.
        Assert.Single(images.Where(row => row.IsMain));
    }

    [Fact]
    public async Task A_reorder_that_names_another_products_image_is_refused()
    {
        var image = await UploadAsync(Png(600, 600));

        await using var database = NewContext();
        var handler = new ReorderProductImagesCommandHandler(new ProductRepository(database));

        var result = await handler.Handle(
            new ReorderProductImagesCommand(_productId, [image.ImageId!.Value, Guid.NewGuid()]),
            CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task A_non_image_is_refused_and_leaves_nothing_behind()
    {
        var result = await UploadAsync("not a photo"u8.ToArray());

        Assert.Equal("image.invalid", result.ErrorCode);
        Assert.Empty(FilesOnDisk());
    }

    [Fact]
    public async Task An_unknown_product_is_refused()
    {
        var handler = new AddProductImageCommandHandler(
            new ProductRepository(NewContext()),
            Storage(),
            new SkiaSharpImageProcessor());

        using var content = new MemoryStream(Png(400, 400));
        var result = await handler.Handle(
            new AddProductImageCommand(Guid.NewGuid(), content),
            CancellationToken.None);

        Assert.Equal("product.not_found", result.ErrorCode);
    }
}
