using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products.Import;

public sealed class ImportProductsCommandHandler(IProductImportReader reader, IProductImportJobStore jobs)
    : IRequestHandler<ImportProductsCommand, ImportProductsResult>
{
    public Task<ImportProductsResult> Handle(ImportProductsCommand request, CancellationToken cancellationToken)
    {
        IReadOnlyList<ProductImportRow> rows;

        try
        {
            rows = reader.Read(request.Content, request.FileName);
        }
        catch (InvalidOperationException)
        {
            return Task.FromResult(ImportProductsResult.Rejected("import.unreadable"));
        }

        if (rows.Count == 0)
        {
            return Task.FromResult(ImportProductsResult.Rejected("import.empty"));
        }

        var job = jobs.Create(rows.Count);
        jobs.Attach(job.Id, rows);

        return Task.FromResult(ImportProductsResult.Queued(job.Id, rows.Count));
    }
}

/// <summary>08: GET /admin/products/import/{jobId}. Null means there is no such job.</summary>
public sealed record ImportJobQuery(Guid JobId) : IRequest<ProductImportJob?>;
