using MediatR;

namespace Shop.Application.Catalog.Categories;

public sealed record UpdateCategoryCommand(Guid Id, CategoryInput Category) : IRequest<CategoryCommandResult>;
