using Shop.Domain.Content;

namespace Shop.Application.Common.Interfaces;

public interface IContentRepository
{
    Task<IReadOnlyList<Banner>> BannersAsync(bool includeHidden, CancellationToken cancellationToken);

    Task<Banner?> FindBannerAsync(Guid id, CancellationToken cancellationToken);

    Task AddBannerAsync(Banner banner, CancellationToken cancellationToken);

    Task SaveBannerAsync(Banner banner, CancellationToken cancellationToken);

    Task<IReadOnlyList<HomeSection>> SectionsAsync(CancellationToken cancellationToken);

    Task<HomeSection?> FindSectionAsync(Guid id, CancellationToken cancellationToken);

    Task AddSectionAsync(HomeSection section, CancellationToken cancellationToken);

    Task SaveSectionAsync(HomeSection section, CancellationToken cancellationToken);

    Task RemoveSectionAsync(HomeSection section, CancellationToken cancellationToken);

    Task<IReadOnlyList<MenuItem>> MenuAsync(string code, CancellationToken cancellationToken);

    Task ReplaceMenuAsync(string code, IReadOnlyList<MenuItem> items, CancellationToken cancellationToken);
}
