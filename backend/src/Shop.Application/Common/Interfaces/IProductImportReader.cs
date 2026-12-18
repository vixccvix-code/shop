using Shop.Application.Catalog.Products.Import;

namespace Shop.Application.Common.Interfaces;

/// <summary>Reads an xlsx or csv upload into rows. Implemented in Infrastructure, where the library lives.</summary>
public interface IProductImportReader
{
    /// <summary>Throws <see cref="InvalidOperationException"/> when the file cannot be read at all.</summary>
    IReadOnlyList<ProductImportRow> Read(Stream content, string fileName);
}

/// <summary>
/// The queue 08's {jobId} implies. In memory on purpose: 07's data model has no import-job table, and
/// inventing one would be a schema change the spec does not describe, so a restart drops pending jobs.
/// A durable version needs a table and that is a decision, not a detail.
/// </summary>
public interface IProductImportJobStore
{
    ProductImportJob Create(int total);

    void Attach(Guid jobId, IReadOnlyList<ProductImportRow> rows);

    ProductImportJob? Get(Guid jobId);

    IReadOnlyList<ProductImportRow>? TakeRows(Guid jobId);

    void Update(Guid jobId, ProductImportStatus status, int created, int updated, IReadOnlyList<ProductImportError> errors, DateTimeOffset? completedAt);

    Guid? NextQueued();
}
