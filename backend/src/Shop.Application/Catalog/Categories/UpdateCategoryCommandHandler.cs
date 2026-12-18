using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Catalog.Categories;

public sealed class UpdateCategoryCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<UpdateCategoryCommand, CategoryCommandResult>
{
    public async Task<CategoryCommandResult> Handle(UpdateCategoryCommand request, CancellationToken cancellationToken)
    {
        var category = await catalog.FindCategoryAsync(request.Id, cancellationToken);

        if (category is null)
        {
            return CategoryCommandResult.Rejected("category.not_found");
        }

        var input = request.Category;

        if (input.ParentId == category.Id)
        {
            return CategoryCommandResult.Rejected("category.parent_is_self");
        }

        if (await catalog.CategorySlugExistsAsync(input.Slug.Trim(), category.Id, cancellationToken))
        {
            return CategoryCommandResult.Rejected("category.slug_taken");
        }

        category.ParentId = input.ParentId;
        category.NameAr = input.NameAr.Trim();
        category.NameEn = string.IsNullOrWhiteSpace(input.NameEn) ? null : input.NameEn.Trim();
        category.Slug = input.Slug.Trim();
        category.ImageUrl = input.ImageUrl;
        category.Icon = input.Icon;
        category.ShowInMenu = input.ShowInMenu;
        category.IsActive = input.IsActive;
        category.SeoTitle = input.SeoTitle;
        category.SeoDescription = input.SeoDescription;
        category.UpdatedAt = DateTimeOffset.UtcNow;

        await catalog.SaveChangesAsync(cancellationToken);

        return CategoryCommandResult.Done(category.Id);
    }
}
