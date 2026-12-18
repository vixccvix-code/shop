using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Categories;

public sealed class CreateCategoryCommandHandler(ICatalogStructureRepository catalog, IStorefrontRevalidator revalidator)
    : IRequestHandler<CreateCategoryCommand, CategoryCommandResult>
{
    public async Task<CategoryCommandResult> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var input = request.Category;

        if (await catalog.CategorySlugExistsAsync(input.Slug.Trim(), null, cancellationToken))
        {
            return CategoryCommandResult.Rejected("category.slug_taken");
        }

        var now = DateTimeOffset.UtcNow;
        var category = new Category
        {
            Id = Guid.NewGuid(),
            ParentId = input.ParentId,
            NameAr = input.NameAr.Trim(),
            NameEn = string.IsNullOrWhiteSpace(input.NameEn) ? null : input.NameEn.Trim(),
            Slug = input.Slug.Trim(),
            ImageUrl = input.ImageUrl,
            Icon = input.Icon,
            ShowInMenu = input.ShowInMenu,
            IsActive = input.IsActive,
            SeoTitle = input.SeoTitle,
            SeoDescription = input.SeoDescription,
            SortOrder = await catalog.NextCategorySortOrderAsync(input.ParentId, cancellationToken),
            CreatedAt = now,
            UpdatedAt = now
        };

        await catalog.AddCategoryAsync(category, cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);

        // The category tree feeds the header nav and the footer; without this the shop keeps the old nav
        // until its 60-second window expires, which reads as the change not having saved.
        await revalidator.RevalidateAsync(["catalog"], cancellationToken);

        return CategoryCommandResult.Done(category.Id);
    }
}
