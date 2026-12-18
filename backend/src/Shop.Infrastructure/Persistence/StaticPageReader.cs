using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence;

public sealed class StaticPageReader(ShopDbContext database) : IStaticPageReader
{
    public Task<StaticPage?> FindPublishedAsync(string slug, CancellationToken cancellationToken) =>
        database.StaticPages.FirstOrDefaultAsync(page => page.Slug == slug && page.IsPublished, cancellationToken);
}
