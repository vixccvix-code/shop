using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence;

public sealed class StaticPageRepository(ShopDbContext database) : IStaticPageRepository
{
    public async Task<IReadOnlyList<StaticPage>> AllAsync(CancellationToken cancellationToken) =>
        await database.StaticPages.AsNoTracking().OrderBy(page => page.Slug).ToListAsync(cancellationToken);

    public Task<StaticPage?> FindAsync(string slug, CancellationToken cancellationToken) =>
        database.StaticPages.FirstOrDefaultAsync(page => page.Slug == slug, cancellationToken);

    public async Task AddAsync(StaticPage page, CancellationToken cancellationToken) =>
        await database.StaticPages.AddAsync(page, cancellationToken);

    public async Task SaveAsync(StaticPage page, CancellationToken cancellationToken)
    {
        page.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(StaticPage page, CancellationToken cancellationToken)
    {
        database.StaticPages.Remove(page);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task AddMessageAsync(ContactMessage message, CancellationToken cancellationToken)
    {
        await database.ContactMessages.AddAsync(message, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ContactMessage>> MessagesAsync(CancellationToken cancellationToken) =>
        await database.ContactMessages.AsNoTracking().OrderByDescending(message => message.CreatedAt).ToListAsync(cancellationToken);

    public async Task<bool> MarkMessageReadAsync(Guid id, CancellationToken cancellationToken)
    {
        var affected = await database.ContactMessages
            .Where(message => message.Id == id && !message.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(message => message.IsRead, true), cancellationToken);

        // Already read is not a failure; the caller only needs to know the row exists.
        return affected == 1 || await database.ContactMessages.AnyAsync(message => message.Id == id, cancellationToken);
    }
}
