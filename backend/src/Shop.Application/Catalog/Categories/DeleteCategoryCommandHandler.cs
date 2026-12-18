using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Categories;

/// <summary>08: DELETE /admin/categories/{id} is a soft delete, like products.</summary>
public sealed class DeleteCategoryCommandHandler(ICatalogStructureRepository catalog, IStorefrontRevalidator revalidator)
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

        // The category tree feeds the header nav and the footer; without this the shop keeps the old nav
        // until its 60-second window expires, which reads as the change not having saved.
        await revalidator.RevalidateAsync(["catalog"], cancellationToken);

        return CategoryCommandResult.Done(category.Id);
    }
}
