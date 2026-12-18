using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Categories;

public sealed class CategoryTreeQueryHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<CategoryTreeQuery, IReadOnlyList<CategoryNode>>
{
    public async Task<IReadOnlyList<CategoryNode>> Handle(CategoryTreeQuery request, CancellationToken cancellationToken)
    {
        var categories = (await catalog.CategoriesAsync(cancellationToken))
            .Where(category => !category.IsDeleted)
            .ToList();

        return Build(categories, parentId: null);
    }

    private static List<CategoryNode> Build(IReadOnlyList<Category> categories, Guid? parentId) =>
        categories
            .Where(category => category.ParentId == parentId)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.NameAr, StringComparer.Ordinal)
            .Select(category => new CategoryNode(
                category.Id,
                category.ParentId,
                category.NameAr,
                category.NameEn,
                category.Slug,
                category.ImageUrl,
                category.Icon,
                category.SortOrder,
                category.ShowInMenu,
                category.IsActive,
                Build(categories, category.Id)))
            .ToList();
}
