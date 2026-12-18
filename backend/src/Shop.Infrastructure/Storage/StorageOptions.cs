namespace Shop.Infrastructure.Storage;

/// <summary>
/// Where uploads go. Local disk is the development default (06 §3 allows wwwroot); the same
/// interface is what an S3 or MinIO implementation would fill later.
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>Absolute or relative directory the files are written to.</summary>
    public string LocalRoot { get; set; } = "wwwroot/uploads";

    /// <summary>Prefix the stored path is published under, so the API can serve it.</summary>
    public string PublicBaseUrl { get; set; } = "/uploads";
}
