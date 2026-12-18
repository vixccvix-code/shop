using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: PUT /admin/products/{id}.</summary>
public sealed record UpdateProductCommand(Guid Id, ProductInput Product) : IRequest<UpdateProductResult>;
