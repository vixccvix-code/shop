using Microsoft.Extensions.Options;
using Shop.Application.Common.Interfaces;

namespace Shop.Infrastructure.Storage;

/// <summary>Writes under one root directory and answers with the URL the API serves it from.</summary>
public sealed class LocalFileStorage(IOptions<StorageOptions> options) : IFileStorage, IFileStorageHealth
{
    private readonly StorageOptions _options = options.Value;

    private string Root => Path.GetFullPath(_options.LocalRoot);

    private string Resolve(string path)
    {
        var full = Path.GetFullPath(Path.Combine(Root, path));

        // A path that escapes the root is a bug or an attack, never a legitimate upload.
        if (!full.StartsWith(Root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The path '{path}' resolves outside the storage root.");
        }

        return full;
    }

    public async Task<string> SaveAsync(string path, Stream content, CancellationToken cancellationToken)
    {
        var full = Resolve(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        await using (var file = File.Create(full))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        return $"{_options.PublicBaseUrl.TrimEnd('/')}/{path.Replace('\\', '/')}";
    }

    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken) =>
        Task.FromResult(File.Exists(Resolve(path)));

    public Task DeleteAsync(string path, CancellationToken cancellationToken)
    {
        var full = Resolve(path);

        if (File.Exists(full))
        {
            File.Delete(full);
        }

        return Task.CompletedTask;
    }

    public Task<Stream?> OpenReadAsync(string path, CancellationToken cancellationToken)
    {
        var full = Resolve(path);

        if (!File.Exists(full))
        {
            return Task.FromResult<Stream?>(null);
        }

        return Task.FromResult<Stream?>(File.OpenRead(full));
    }

    public string? PathFromUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var prefix = _options.PublicBaseUrl.TrimEnd('/') + "/";

        return url.StartsWith(prefix, StringComparison.Ordinal) ? url[prefix.Length..] : null;
    }

    public Task<bool> IsWritableAsync(CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(Root);
            var probe = Path.Combine(Root, $".health-{Guid.NewGuid():N}");

            File.WriteAllText(probe, "ok");
            File.Delete(probe);

            return Task.FromResult(true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(false);
        }
    }
}
