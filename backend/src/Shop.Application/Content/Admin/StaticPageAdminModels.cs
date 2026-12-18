using MediatR;

namespace Shop.Application.Content.Admin;

public sealed record AdminStaticPage(Guid Id, string Slug, string TitleAr, string? TitleEn, string? ContentAr, string? ContentEn, bool IsPublished, DateTimeOffset UpdatedAt);

public sealed record StaticPageInput(string Slug, string TitleAr, string? TitleEn, string? ContentAr, string? ContentEn, bool IsPublished);

public sealed record AdminStaticPagesQuery : IRequest<IReadOnlyList<AdminStaticPage>>;

public sealed record AdminStaticPageQuery(string Slug) : IRequest<AdminStaticPage?>;

public sealed record CreateStaticPageCommand(StaticPageInput Page) : IRequest<AdminStaticPage?>;

public sealed record UpdateStaticPageCommand(string Slug, StaticPageInput Page) : IRequest<AdminStaticPage?>;

public sealed record DeleteStaticPageCommand(string Slug) : IRequest<bool>;

public sealed record ContactMessageView(Guid Id, string Name, string? Phone, string? Email, string Message, bool IsRead, DateTimeOffset CreatedAt);

public sealed record ContactMessagesQuery : IRequest<IReadOnlyList<ContactMessageView>>;

public sealed record MarkContactMessageReadCommand(Guid Id) : IRequest<bool>;

/// <summary>08 line 22: the shop's contact form. Public, and it stores rather than sends.</summary>
public sealed record SubmitContactMessageCommand(string Name, string? Phone, string? Email, string Message) : IRequest<bool>;
