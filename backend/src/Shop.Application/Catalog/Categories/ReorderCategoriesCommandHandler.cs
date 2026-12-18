using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Categories;

public sealed class ReorderCategoriesCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<ReorderCategoriesCommand, bool>
{
    public async Task<bool> Handle(ReorderCategoriesCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var position in request.Positions)
        {
            var category = await catalog.FindCategoryAsync(position.Id, cancellationToken);

            if (category is null)
            {
                return false;
            }

            // A category cannot become its own parent; the tree would stop being a tree.
            if (position.ParentId == category.Id)
            {
                return false;
            }

            category.ParentId = position.ParentId;
            category.SortOrder = position.SortOrder;
            category.UpdatedAt = now;
        }

        await catalog.SaveChangesAsync(cancellationToken);

        return true;
    }
}
