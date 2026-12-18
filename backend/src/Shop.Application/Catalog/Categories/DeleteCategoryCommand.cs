using MediatR;

namespace Shop.Application.Catalog.Categories;

public sealed record DeleteCategoryCommand(Guid Id) : IRequest<CategoryCommandResult>;
