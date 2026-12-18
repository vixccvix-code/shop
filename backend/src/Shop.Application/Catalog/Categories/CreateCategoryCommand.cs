using MediatR;

namespace Shop.Application.Catalog.Categories;

public sealed record CreateCategoryCommand(CategoryInput Category) : IRequest<CategoryCommandResult>;
