using MediatR;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: PATCH /admin/products/{id}/status.</summary>
public sealed record PatchProductStatusCommand(Guid Id, ProductStatus Status) : IRequest<bool>;
