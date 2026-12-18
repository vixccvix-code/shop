namespace Shop.Application.Common.Interfaces;

/// <summary>
/// 06 §3 names IFileStorage as the Application's view of file storage (MinIO/S3 or wwwroot), so the
/// use cases never know where the bytes live.
/// </summary>
public interface IFileStorage
{
    /// <summary>Writes the content at <paramref name="path"/> and returns the URL clients use for it.</summary>
    Task<string> SaveAsync(string path, Stream content, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(string path, CancellationToken cancellationToken);

    Task DeleteAsync(string path, CancellationToken cancellationToken);

    Task<Stream?> OpenReadAsync(string path, CancellationToken cancellationToken);

    /// <summary>The stored path behind a URL this storage produced, or null when the URL is not ours.</summary>
    string? PathFromUrl(string? url);
}
