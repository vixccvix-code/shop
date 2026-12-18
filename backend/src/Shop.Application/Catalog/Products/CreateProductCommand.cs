using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08-api-contract.md: POST /admin/products.</summary>
public sealed record CreateProductCommand(ProductInput Product) : IRequest<CreateProductResult>;
