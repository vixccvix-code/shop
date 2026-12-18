using MediatR;

namespace Shop.Application.Content;

/// <summary>08 line 20: GET /pages/{slug}. Public, and only published pages.</summary>
public sealed record StaticPageView(Guid Id, string Slug, string TitleAr, string? TitleEn, string? ContentAr, string? ContentEn, DateTimeOffset UpdatedAt);

public sealed record GetStaticPageQuery(string Slug) : IRequest<StaticPageView?>;
