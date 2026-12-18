using MediatR;

namespace Shop.Application.Catalog.Products.Import;

/// <summary>08: POST /admin/products/import answers {jobId} and the work happens behind it.</summary>
public sealed record ImportProductsCommand(Stream Content, string FileName) : IRequest<ImportProductsResult>;

public sealed record ImportProductsResult(Guid? JobId, string? ErrorCode, int Total)
{
    public static ImportProductsResult Queued(Guid jobId, int total) => new(jobId, null, total);

    public static ImportProductsResult Rejected(string errorCode) => new(null, errorCode, 0);
}
