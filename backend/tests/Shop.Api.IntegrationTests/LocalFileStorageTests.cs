using Microsoft.Extensions.Options;
using Shop.Infrastructure.Storage;

namespace Shop.Api.IntegrationTests;

/// <summary>T103: the local IFileStorage implementation, including the path guard.</summary>
public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"shop-storage-{Guid.NewGuid():N}");

    private LocalFileStorage Storage() =>
        new(Options.Create(new StorageOptions { LocalRoot = _root, PublicBaseUrl = "/uploads" }));

    [Fact]
    public async Task A_file_round_trips_and_answers_with_its_public_url()
    {
        var storage = Storage();
        using var content = new MemoryStream("hello"u8.ToArray());

        var url = await storage.SaveAsync("products/2026/01/a.webp", content, CancellationToken.None);

        Assert.Equal("/uploads/products/2026/01/a.webp", url);
        Assert.True(await storage.ExistsAsync("products/2026/01/a.webp", CancellationToken.None));

        await using var read = await storage.OpenReadAsync("products/2026/01/a.webp", CancellationToken.None);
        using var reader = new StreamReader(read!);
        Assert.Equal("hello", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Deleting_removes_the_file_and_a_missing_file_reads_as_null()
    {
        var storage = Storage();
        using var content = new MemoryStream("bye"u8.ToArray());
        await storage.SaveAsync("a.webp", content, CancellationToken.None);

        await storage.DeleteAsync("a.webp", CancellationToken.None);

        Assert.False(await storage.ExistsAsync("a.webp", CancellationToken.None));
        Assert.Null(await storage.OpenReadAsync("a.webp", CancellationToken.None));
    }

    [Fact]
    public async Task A_path_that_climbs_out_of_the_root_is_refused()
    {
        var storage = Storage();
        using var content = new MemoryStream("nope"u8.ToArray());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => storage.SaveAsync("../escaped.webp", content, CancellationToken.None));
    }

    [Fact]
    public async Task The_root_answers_the_health_probe()
    {
        Assert.True(await Storage().IsWritableAsync(CancellationToken.None));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
