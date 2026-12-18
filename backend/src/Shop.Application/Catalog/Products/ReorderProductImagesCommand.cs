using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>08: PUT /admin/products/{id}/images/order and PUT /admin/products/{id}/images/{imageId}/main.</summary>
public sealed record ReorderProductImagesCommand(Guid ProductId, IReadOnlyList<Guid> ImageIds) : IRequest<bool>;

public sealed record SetMainProductImageCommand(Guid ProductId, Guid ImageId) : IRequest<bool>;
