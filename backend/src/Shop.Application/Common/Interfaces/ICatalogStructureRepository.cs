using Shop.Domain.Catalog;

namespace Shop.Application.Common.Interfaces;

/// <summary>
/// The catalog structure the admin edits outside a product: categories, brands and tags
/// (08's "Catalog structure" section). One interface because they are read and written together.
/// </summary>
public interface ICatalogStructureRepository
{
    Task<IReadOnlyList<Category>> CategoriesAsync(CancellationToken cancellationToken);

    Task<Category?> FindCategoryAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CategorySlugExistsAsync(string slug, Guid? exceptCategoryId, CancellationToken cancellationToken);

    Task AddCategoryAsync(Category category, CancellationToken cancellationToken);

    Task<int> NextCategorySortOrderAsync(Guid? parentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<Brand>> BrandsAsync(CancellationToken cancellationToken);

    Task<Brand?> FindBrandAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> BrandSlugExistsAsync(string slug, Guid? exceptBrandId, CancellationToken cancellationToken);

    Task AddBrandAsync(Brand brand, CancellationToken cancellationToken);

    Task<IReadOnlyList<Tag>> TagsAsync(CancellationToken cancellationToken);

    Task<Tag?> FindTagAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> TagCodeExistsAsync(string code, Guid? exceptTagId, CancellationToken cancellationToken);

    Task AddTagAsync(Tag tag, CancellationToken cancellationToken);

    Task RemoveTagAsync(Tag tag, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
