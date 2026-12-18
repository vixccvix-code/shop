using MediatR;

namespace Shop.Application.Catalog.Products;

/// <summary>
/// 08-api-contract.md: PATCH /admin/products/{id}/price, the inline price edit. The sale price is
/// recomputed the same way the create and update paths do it.
/// </summary>
public sealed record PatchProductPriceCommand(Guid Id, decimal Price, ProductDiscountInput? Discount)
    : IRequest<bool>;
