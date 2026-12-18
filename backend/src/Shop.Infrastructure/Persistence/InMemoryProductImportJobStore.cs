using System.Collections.Concurrent;
using Shop.Application.Catalog.Products.Import;
using Shop.Application.Common.Interfaces;

namespace Shop.Infrastructure.Persistence;

/// <summary>
/// Jobs live in memory. 07's data model has no table for them, so persisting would be a schema
/// change the spec does not describe; the consequence, a restart dropping pending imports, is stated
/// in the interface rather than hidden here.
/// </summary>
public sealed class InMemoryProductImportJobStore : IProductImportJobStore
{
    private readonly ConcurrentDictionary<Guid, ProductImportJob> _jobs = new();
    private readonly ConcurrentDictionary<Guid, IReadOnlyList<ProductImportRow>> _rows = new();
    private readonly ConcurrentQueue<Guid> _queued = new();

    public ProductImportJob Create(int total)
    {
        var job = new ProductImportJob(Guid.NewGuid(), ProductImportStatus.Queued, total, 0, 0, [], DateTimeOffset.UtcNow, null);

        _jobs[job.Id] = job;
        _queued.Enqueue(job.Id);

        return job;
    }

    public void Attach(Guid jobId, IReadOnlyList<ProductImportRow> rows) => _rows[jobId] = rows;

    public ProductImportJob? Get(Guid jobId) => _jobs.TryGetValue(jobId, out var job) ? job : null;

    public IReadOnlyList<ProductImportRow>? TakeRows(Guid jobId) =>
        _rows.TryRemove(jobId, out var rows) ? rows : null;

    public void Update(
        Guid jobId,
        ProductImportStatus status,
        int created,
        int updated,
        IReadOnlyList<ProductImportError> errors,
        DateTimeOffset? completedAt)
    {
        if (_jobs.TryGetValue(jobId, out var job))
        {
            _jobs[jobId] = job with
            {
                Status = status,
                Created = created,
                Updated = updated,
                Errors = errors,
                CompletedAt = completedAt
            };
        }
    }

    public Guid? NextQueued() => _queued.TryDequeue(out var id) ? id : null;
}
