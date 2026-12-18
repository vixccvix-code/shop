using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Content;

namespace Shop.Application.Content.Admin;

public sealed class AdminStaticPagesQueryHandler(IStaticPageRepository pages)
    : IRequestHandler<AdminStaticPagesQuery, IReadOnlyList<AdminStaticPage>>
{
    public async Task<IReadOnlyList<AdminStaticPage>> Handle(AdminStaticPagesQuery request, CancellationToken cancellationToken) =>
        (await pages.AllAsync(cancellationToken)).Select(ToView).ToList();

    internal static AdminStaticPage ToView(StaticPage page) =>
        new(page.Id, page.Slug, page.TitleAr, page.TitleEn, page.ContentAr, page.ContentEn, page.IsPublished, page.UpdatedAt);
}

public sealed class AdminStaticPageQueryHandler(IStaticPageRepository pages)
    : IRequestHandler<AdminStaticPageQuery, AdminStaticPage?>
{
    public async Task<AdminStaticPage?> Handle(AdminStaticPageQuery request, CancellationToken cancellationToken)
    {
        var page = await pages.FindAsync(request.Slug, cancellationToken);

        return page is null ? null : AdminStaticPagesQueryHandler.ToView(page);
    }
}

public sealed class CreateStaticPageCommandHandler(IStaticPageRepository pages, IStorefrontRevalidator revalidator)
    : IRequestHandler<CreateStaticPageCommand, AdminStaticPage?>
{
    public async Task<AdminStaticPage?> Handle(CreateStaticPageCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Page.Slug) || string.IsNullOrWhiteSpace(request.Page.TitleAr))
        {
            return null;
        }

        var slug = request.Page.Slug.Trim().ToLowerInvariant();

        if (await pages.FindAsync(slug, cancellationToken) is not null)
        {
            return null;
        }

        var page = new StaticPage
        {
            Id = Guid.NewGuid(),
            Slug = slug,
            TitleAr = request.Page.TitleAr.Trim(),
            TitleEn = request.Page.TitleEn?.Trim(),
            ContentAr = request.Page.ContentAr,
            ContentEn = request.Page.ContentEn,
            IsPublished = request.Page.IsPublished,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await pages.AddAsync(page, cancellationToken);
        await pages.SaveAsync(page, cancellationToken);

        // A page is read on the storefront's footer and on the product page's tabs, so a change has to reach
        // them rather than wait for the cache window.
        await revalidator.RevalidateAsync(["pages"], cancellationToken);

        return AdminStaticPagesQueryHandler.ToView(page);
    }
}

public sealed class UpdateStaticPageCommandHandler(IStaticPageRepository pages, IStorefrontRevalidator revalidator)
    : IRequestHandler<UpdateStaticPageCommand, AdminStaticPage?>
{
    public async Task<AdminStaticPage?> Handle(UpdateStaticPageCommand request, CancellationToken cancellationToken)
    {
        var page = await pages.FindAsync(request.Slug, cancellationToken);

        if (page is null)
        {
            return null;
        }

        page.TitleAr = request.Page.TitleAr.Trim();
        page.TitleEn = request.Page.TitleEn?.Trim();
        page.ContentAr = request.Page.ContentAr;
        page.ContentEn = request.Page.ContentEn;
        page.IsPublished = request.Page.IsPublished;

        await pages.SaveAsync(page, cancellationToken);
        await revalidator.RevalidateAsync(["pages"], cancellationToken);

        return AdminStaticPagesQueryHandler.ToView(page);
    }
}

public sealed class DeleteStaticPageCommandHandler(IStaticPageRepository pages, IStorefrontRevalidator revalidator)
    : IRequestHandler<DeleteStaticPageCommand, bool>
{
    public async Task<bool> Handle(DeleteStaticPageCommand request, CancellationToken cancellationToken)
    {
        var page = await pages.FindAsync(request.Slug, cancellationToken);

        if (page is null)
        {
            return false;
        }

        await pages.RemoveAsync(page, cancellationToken);
        await revalidator.RevalidateAsync(["pages"], cancellationToken);

        return true;
    }
}

public sealed class ContactMessagesQueryHandler(IStaticPageRepository pages)
    : IRequestHandler<ContactMessagesQuery, IReadOnlyList<ContactMessageView>>
{
    public async Task<IReadOnlyList<ContactMessageView>> Handle(ContactMessagesQuery request, CancellationToken cancellationToken) =>
        (await pages.MessagesAsync(cancellationToken))
            .Select(message => new ContactMessageView(message.Id, message.Name, message.Phone, message.Email, message.Message, message.IsRead, message.CreatedAt))
            .ToList();
}

public sealed class MarkContactMessageReadCommandHandler(IStaticPageRepository pages)
    : IRequestHandler<MarkContactMessageReadCommand, bool>
{
    public Task<bool> Handle(MarkContactMessageReadCommand request, CancellationToken cancellationToken) =>
        pages.MarkMessageReadAsync(request.Id, cancellationToken);
}

public sealed class SubmitContactMessageCommandHandler(IStaticPageRepository pages)
    : IRequestHandler<SubmitContactMessageCommand, bool>
{
    public async Task<bool> Handle(SubmitContactMessageCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Message))
        {
            return false;
        }

        await pages.AddMessageAsync(new ContactMessage
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            Message = request.Message.Trim(),
            IsRead = false,
            CreatedAt = DateTimeOffset.UtcNow
        }, cancellationToken);

        return true;
    }
}
