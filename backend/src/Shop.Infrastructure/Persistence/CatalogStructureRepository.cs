using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Infrastructure.Persistence;

public sealed class CatalogStructureRepository(ShopDbContext database) : ICatalogStructureRepository
{
    public async Task<IReadOnlyList<Category>> CategoriesAsync(CancellationToken cancellationToken) =>
        await database.Categories.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Category?> FindCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        database.Categories.FirstOrDefaultAsync(category => category.Id == id && !category.IsDeleted, cancellationToken);

    public Task<bool> CategorySlugExistsAsync(string slug, Guid? exceptCategoryId, CancellationToken cancellationToken) =>
        database.Categories.AnyAsync(
            category => category.Slug == slug && (exceptCategoryId == null || category.Id != exceptCategoryId),
            cancellationToken);

    public Task AddCategoryAsync(Category category, CancellationToken cancellationToken)
    {
        database.Categories.Add(category);
        return Task.CompletedTask;
    }

    public async Task<int> NextCategorySortOrderAsync(Guid? parentId, CancellationToken cancellationToken)
    {
        var current = await database.Categories
            .Where(category => category.ParentId == parentId)
            .Select(category => (int?)category.SortOrder)
            .MaxAsync(cancellationToken);

        return (current ?? -1) + 1;
    }

    public async Task<IReadOnlyList<Brand>> BrandsAsync(CancellationToken cancellationToken) =>
        await database.Brands.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Brand?> FindBrandAsync(Guid id, CancellationToken cancellationToken) =>
        database.Brands.FirstOrDefaultAsync(brand => brand.Id == id && !brand.IsDeleted, cancellationToken);

    public Task<bool> BrandSlugExistsAsync(string slug, Guid? exceptBrandId, CancellationToken cancellationToken) =>
        database.Brands.AnyAsync(
            brand => brand.Slug == slug && (exceptBrandId == null || brand.Id != exceptBrandId),
            cancellationToken);

    public Task AddBrandAsync(Brand brand, CancellationToken cancellationToken)
    {
        database.Brands.Add(brand);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Tag>> TagsAsync(CancellationToken cancellationToken) =>
        await database.Tags.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Tag?> FindTagAsync(Guid id, CancellationToken cancellationToken) =>
        database.Tags.FirstOrDefaultAsync(tag => tag.Id == id, cancellationToken);

    public Task<bool> TagCodeExistsAsync(string code, Guid? exceptTagId, CancellationToken cancellationToken) =>
        database.Tags.AnyAsync(
            tag => tag.Code == code && (exceptTagId == null || tag.Id != exceptTagId),
            cancellationToken);

    public Task AddTagAsync(Tag tag, CancellationToken cancellationToken)
    {
        database.Tags.Add(tag);
        return Task.CompletedTask;
    }

    public Task RemoveTagAsync(Tag tag, CancellationToken cancellationToken)
    {
        database.Tags.Remove(tag);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);
}
