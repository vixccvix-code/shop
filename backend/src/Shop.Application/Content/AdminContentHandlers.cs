using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Content;

namespace Shop.Application.Content;

public sealed class AdminBannersQueryHandler(IContentRepository content)
    : IRequestHandler<AdminBannersQuery, IReadOnlyList<BannerView>>
{
    public async Task<IReadOnlyList<BannerView>> Handle(AdminBannersQuery request, CancellationToken cancellationToken) =>
        (await content.BannersAsync(includeHidden: true, cancellationToken))
            .Select(banner => new BannerView(banner.Id, banner.ToInput()))
            .ToList();
}

public sealed class GetBannerQueryHandler(IContentRepository content) : IRequestHandler<GetBannerQuery, BannerView?>
{
    public async Task<BannerView?> Handle(GetBannerQuery request, CancellationToken cancellationToken)
    {
        var banner = await content.FindBannerAsync(request.Id, cancellationToken);

        return banner is null ? null : new BannerView(banner.Id, banner.ToInput());
    }
}

public sealed class CreateBannerCommandHandler(IContentRepository content, ICurrentUser currentUser, IStorefrontRevalidator revalidator)
    : IRequestHandler<CreateBannerCommand, BannerView?>
{
    public async Task<BannerView?> Handle(CreateBannerCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Banner.ImageDesktopUrl))
        {
            return null;
        }

        var banner = new Banner { Id = Guid.NewGuid(), CreatedAt = DateTimeOffset.UtcNow };
        banner.Apply(request.Banner);

        await content.AddBannerAsync(banner, cancellationToken);
        await content.SaveBannerAsync(banner, cancellationToken);

        // The homepage is cached on the storefront. A banner change that waits for the cache window reads as a
        // save that did not happen — the same bug the nav and the contact block each had.
        await revalidator.RevalidateAsync(["home"], cancellationToken);

        return new BannerView(banner.Id, banner.ToInput());
    }
}

public sealed class UpdateBannerCommandHandler(IContentRepository content, IStorefrontRevalidator revalidator) : IRequestHandler<UpdateBannerCommand, BannerView?>
{
    public async Task<BannerView?> Handle(UpdateBannerCommand request, CancellationToken cancellationToken)
    {
        var banner = await content.FindBannerAsync(request.Id, cancellationToken);

        if (banner is null)
        {
            return null;
        }

        banner.Apply(request.Banner);
        await content.SaveBannerAsync(banner, cancellationToken);
        await revalidator.RevalidateAsync(["home"], cancellationToken);

        return new BannerView(banner.Id, banner.ToInput());
    }
}

public sealed class DeleteBannerCommandHandler(IContentRepository content, IStorefrontRevalidator revalidator) : IRequestHandler<DeleteBannerCommand, bool>
{
    public async Task<bool> Handle(DeleteBannerCommand request, CancellationToken cancellationToken)
    {
        var banner = await content.FindBannerAsync(request.Id, cancellationToken);

        if (banner is null)
        {
            return false;
        }

        // 07 keeps a deleted flag rather than removing the row, so a banner's history survives.
        banner.IsDeleted = true;
        await content.SaveBannerAsync(banner, cancellationToken);
        await revalidator.RevalidateAsync(["home"], cancellationToken);

        return true;
    }
}

public sealed class AdminHomeSectionsQueryHandler(IContentRepository content)
    : IRequestHandler<AdminHomeSectionsQuery, IReadOnlyList<SectionView>>
{
    public async Task<IReadOnlyList<SectionView>> Handle(AdminHomeSectionsQuery request, CancellationToken cancellationToken) =>
        (await content.SectionsAsync(cancellationToken))
            .Select(section => new SectionView(section.Id, new SectionInput(
                section.Type.ToWire(),
                section.TitleAr,
                section.TitleEn,
                section.SeeAllLink,
                section.Config,
                section.SortOrder,
                section.IsVisible,
                section.StartsAt,
                section.EndsAt)))
            .ToList();
}

public sealed class CreateSectionCommandHandler(IContentRepository content)
    : IRequestHandler<CreateSectionCommand, SectionView?>
{
    public async Task<SectionView?> Handle(CreateSectionCommand request, CancellationToken cancellationToken)
    {
        var section = new HomeSection
        {
            Id = Guid.NewGuid(),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            Type = ContentWire.ParseSection(request.Section.Type),
            TitleAr = request.Section.TitleAr,
            TitleEn = request.Section.TitleEn,
            SeeAllLink = request.Section.SeeAllLink,
            Config = string.IsNullOrWhiteSpace(request.Section.Config) ? "{}" : request.Section.Config,
            SortOrder = request.Section.SortOrder,
            IsVisible = request.Section.IsVisible,
            StartsAt = request.Section.StartsAt,
            EndsAt = request.Section.EndsAt
        };

        await content.AddSectionAsync(section, cancellationToken);
        await content.SaveSectionAsync(section, cancellationToken);

        return new SectionView(section.Id, request.Section);
    }
}

public sealed class UpdateSectionCommandHandler(IContentRepository content) : IRequestHandler<UpdateSectionCommand, SectionView?>
{
    public async Task<SectionView?> Handle(UpdateSectionCommand request, CancellationToken cancellationToken)
    {
        var section = await content.FindSectionAsync(request.Id, cancellationToken);

        if (section is null)
        {
            return null;
        }

        section.Type = ContentWire.ParseSection(request.Section.Type);
        section.TitleAr = request.Section.TitleAr;
        section.TitleEn = request.Section.TitleEn;
        section.SeeAllLink = request.Section.SeeAllLink;
        section.Config = string.IsNullOrWhiteSpace(request.Section.Config) ? "{}" : request.Section.Config;
        section.SortOrder = request.Section.SortOrder;
        section.IsVisible = request.Section.IsVisible;
        section.StartsAt = request.Section.StartsAt;
        section.EndsAt = request.Section.EndsAt;

        await content.SaveSectionAsync(section, cancellationToken);

        return new SectionView(section.Id, request.Section);
    }
}

public sealed class DeleteSectionCommandHandler(IContentRepository content) : IRequestHandler<DeleteSectionCommand, bool>
{
    public async Task<bool> Handle(DeleteSectionCommand request, CancellationToken cancellationToken)
    {
        var section = await content.FindSectionAsync(request.Id, cancellationToken);

        if (section is null)
        {
            return false;
        }

        await content.RemoveSectionAsync(section, cancellationToken);

        return true;
    }
}

public sealed class ReorderSectionsCommandHandler(IContentRepository content) : IRequestHandler<ReorderSectionsCommand, bool>
{
    public async Task<bool> Handle(ReorderSectionsCommand request, CancellationToken cancellationToken)
    {
        var order = 0;

        foreach (var id in request.Ids)
        {
            var section = await content.FindSectionAsync(id, cancellationToken);

            if (section is null)
            {
                continue;
            }

            section.SortOrder = order++;
            await content.SaveSectionAsync(section, cancellationToken);
        }

        return true;
    }
}

/// <summary>08: POST /admin/home/publish drops the cache and tells the storefront to revalidate.</summary>
public sealed class PublishHomeCommandHandler(ISettingsCache cache, IStorefrontRevalidator revalidator)
    : IRequestHandler<PublishHomeCommand, bool>
{
    public async Task<bool> Handle(PublishHomeCommand request, CancellationToken cancellationToken)
    {
        cache.Invalidate();
        await revalidator.RevalidateAsync(["home"], cancellationToken);

        return true;
    }
}

public sealed class GetMenuQueryHandler(IContentRepository content) : IRequestHandler<GetMenuQuery, IReadOnlyList<MenuItemView>>
{
    public async Task<IReadOnlyList<MenuItemView>> Handle(GetMenuQuery request, CancellationToken cancellationToken)
    {
        var items = await content.MenuAsync(request.Code, cancellationToken);

        return Build(items, null);
    }

    private static List<MenuItemView> Build(IReadOnlyList<MenuItem> items, Guid? parentId) =>
        items.Where(item => item.ParentId == parentId)
            .OrderBy(item => item.SortOrder)
            .Select(item => new MenuItemView(
                item.Id,
                item.ParentId,
                item.LabelAr,
                item.LabelEn,
                item.LinkType.ToWire(),
                item.LinkTarget,
                item.SortOrder,
                item.IsActive,
                Build(items, item.Id)))
            .ToList();
}

/// <summary>08 line 149: the whole tree is replaced in one PUT, which is what a drag-and-drop editor sends.</summary>
public sealed class SaveMenuCommandHandler(IContentRepository content) : IRequestHandler<SaveMenuCommand, bool>
{
    public async Task<bool> Handle(SaveMenuCommand request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var items = request.Items.Select(item => new MenuItem
        {
            Id = item.Id ?? Guid.NewGuid(),
            MenuCode = request.Code,
            ParentId = item.ParentId,
            LabelAr = item.LabelAr,
            LabelEn = item.LabelEn,
            LinkType = ContentWire.ParseLink(item.LinkType),
            LinkTarget = item.LinkTarget,
            SortOrder = item.SortOrder,
            IsActive = item.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        await content.ReplaceMenuAsync(request.Code, items, cancellationToken);

        return true;
    }
}
