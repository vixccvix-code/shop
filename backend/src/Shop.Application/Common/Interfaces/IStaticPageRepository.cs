using Shop.Domain.Content;

namespace Shop.Application.Common.Interfaces;

public interface IStaticPageRepository
{
    Task<IReadOnlyList<StaticPage>> AllAsync(CancellationToken cancellationToken);

    Task<StaticPage?> FindAsync(string slug, CancellationToken cancellationToken);

    Task AddAsync(StaticPage page, CancellationToken cancellationToken);

    Task SaveAsync(StaticPage page, CancellationToken cancellationToken);

    Task RemoveAsync(StaticPage page, CancellationToken cancellationToken);

    Task AddMessageAsync(ContactMessage message, CancellationToken cancellationToken);

    Task<IReadOnlyList<ContactMessage>> MessagesAsync(CancellationToken cancellationToken);

    Task<bool> MarkMessageReadAsync(Guid id, CancellationToken cancellationToken);
}
