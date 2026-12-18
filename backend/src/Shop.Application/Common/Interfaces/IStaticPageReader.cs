using Shop.Domain.Content;

namespace Shop.Application.Common.Interfaces;

public interface IStaticPageReader
{
    Task<StaticPage?> FindPublishedAsync(string slug, CancellationToken cancellationToken);
}
