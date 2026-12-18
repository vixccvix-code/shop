using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: GET /admin/products/{id}. Null when there is no such product.</summary>
public sealed record GetProductQuery(Guid Id) : IRequest<ProductDetail?>;
