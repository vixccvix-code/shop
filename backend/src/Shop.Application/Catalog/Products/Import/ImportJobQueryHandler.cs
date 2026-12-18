using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Products.Import;

public sealed class ImportJobQueryHandler(IProductImportJobStore jobs)
    : IRequestHandler<ImportJobQuery, ProductImportJob?>
{
    public Task<ProductImportJob?> Handle(ImportJobQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(jobs.Get(request.JobId));
}
