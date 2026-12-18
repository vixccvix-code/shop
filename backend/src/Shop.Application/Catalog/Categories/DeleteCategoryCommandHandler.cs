using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Categories;

/// <summary>08: DELETE /admin/categories/{id} is a soft delete, like products.</summary>
public sealed class DeleteCategoryCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<DeleteCategoryCommand, CategoryCommandResult>
{
    public async Task<CategoryCommandResult> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await catalog.FindCategoryAsync(request.Id, cancellationToken);

        if (category is null)
        {
            return CategoryCommandResult.Rejected("category.not_found");
        }

        category.IsDeleted = true;
        category.UpdatedAt = DateTimeOffset.UtcNow;

        await catalog.SaveChangesAsync(cancellationToken);

        return CategoryCommandResult.Done(category.Id);
    }
}
