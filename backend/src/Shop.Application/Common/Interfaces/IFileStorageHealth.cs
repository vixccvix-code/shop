namespace Shop.Application.Common.Interfaces;

/// <summary>06 §5: /health covers the database and the storage, so storage exposes a probe.</summary>
public interface IFileStorageHealth
{
    Task<bool> IsWritableAsync(CancellationToken cancellationToken);
}
