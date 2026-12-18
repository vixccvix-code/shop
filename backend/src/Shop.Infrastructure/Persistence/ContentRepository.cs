using Microsoft.EntityFrameworkCore;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Content;

namespace Shop.Infrastructure.Persistence;

public sealed class ContentRepository(ShopDbContext database) : IContentRepository
{
    public async Task<IReadOnlyList<Banner>> BannersAsync(bool includeHidden, CancellationToken cancellationToken)
    {
        var banners = database.Banners.AsNoTracking().Where(banner => !banner.IsDeleted);

        if (!includeHidden)
        {
            var now = DateTimeOffset.UtcNow;
            banners = banners.Where(banner => banner.IsActive
                && (banner.StartsAt == null || banner.StartsAt <= now)
                && (banner.EndsAt == null || banner.EndsAt >= now));
        }

        return await banners.OrderBy(banner => banner.Placement).ThenBy(banner => banner.SortOrder).ToListAsync(cancellationToken);
    }

    public Task<Banner?> FindBannerAsync(Guid id, CancellationToken cancellationToken) =>
        database.Banners.FirstOrDefaultAsync(banner => banner.Id == id && !banner.IsDeleted, cancellationToken);

    public async Task AddBannerAsync(Banner banner, CancellationToken cancellationToken) =>
        await database.Banners.AddAsync(banner, cancellationToken);

    public async Task SaveBannerAsync(Banner banner, CancellationToken cancellationToken)
    {
        banner.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<HomeSection>> SectionsAsync(CancellationToken cancellationToken) =>
        await database.HomeSections.AsNoTracking().OrderBy(section => section.SortOrder).ToListAsync(cancellationToken);

    public Task<HomeSection?> FindSectionAsync(Guid id, CancellationToken cancellationToken) =>
        database.HomeSections.FirstOrDefaultAsync(section => section.Id == id, cancellationToken);

    public async Task AddSectionAsync(HomeSection section, CancellationToken cancellationToken) =>
        await database.HomeSections.AddAsync(section, cancellationToken);

    public async Task SaveSectionAsync(HomeSection section, CancellationToken cancellationToken)
    {
        section.UpdatedAt = DateTimeOffset.UtcNow;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveSectionAsync(HomeSection section, CancellationToken cancellationToken)
    {
        database.HomeSections.Remove(section);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MenuItem>> MenuAsync(string code, CancellationToken cancellationToken) =>
        await database.MenuItems.AsNoTracking()
            .Where(item => item.MenuCode == code)
            .OrderBy(item => item.SortOrder)
            .ToListAsync(cancellationToken);

    public async Task ReplaceMenuAsync(string code, IReadOnlyList<MenuItem> items, CancellationToken cancellationToken)
    {
        var existing = await database.MenuItems.Where(item => item.MenuCode == code).ToListAsync(cancellationToken);
        database.MenuItems.RemoveRange(existing);
        await database.SaveChangesAsync(cancellationToken);

        await database.MenuItems.AddRangeAsync(items, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }
}
