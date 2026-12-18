using Shop.Domain.Catalog;

namespace Shop.Application.Common.Interfaces;

/// <summary>The persistence the product commands and queries need. Implemented in Infrastructure.</summary>
public interface IProductRepository
{
    Task AddAsync(Product product, CancellationToken cancellationToken);

    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> SkuExistsAsync(string sku, Guid? exceptProductId, CancellationToken cancellationToken);

    Task<bool> SlugExistsAsync(string slug, Guid? exceptProductId, CancellationToken cancellationToken);

    /// <summary>BR-6 puts the brand's name into search_text, so the handlers need it.</summary>
    Task<string?> BrandNameAsync(Guid brandId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
