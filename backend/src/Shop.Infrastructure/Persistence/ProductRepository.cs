using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Infrastructure.Persistence;

internal sealed class ProductRepository(ShopDbContext database) : IProductRepository
{
    public Task AddAsync(Product product, CancellationToken cancellationToken)
    {
        database.Products.Add(product);
        return Task.CompletedTask;
    }

    public Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        database.Products
            .Include(product => product.Categories)
            .Include(product => product.Tags)
            .FirstOrDefaultAsync(product => product.Id == id && !product.IsDeleted, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken) =>
        database.Products.AnyAsync(
            product => product.Sku == sku && (exceptProductId == null || product.Id != exceptProductId),
            cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken) =>
        database.Products.AnyAsync(
            product => product.Slug == slug && (exceptProductId == null || product.Id != exceptProductId),
            cancellationToken);

    public Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken) =>
        database.Brands.Where(brand => brand.Id == brandId).Select(brand => brand.NameAr).FirstOrDefaultAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => database.SaveChangesAsync(cancellationToken);
}
