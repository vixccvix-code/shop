using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: DELETE /admin/products/{id} is a soft delete (is_deleted).</summary>
public sealed record DeleteProductCommand(Guid Id) : IRequest<bool>;
