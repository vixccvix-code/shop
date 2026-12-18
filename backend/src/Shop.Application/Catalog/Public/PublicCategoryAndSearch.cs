using MediatR;

namespace Shop.Application.Catalog.Public;

public sealed record BreadcrumbLink(string Name, string Slug);

public sealed record PublicCategoryDetail(
    Guid Id,
    string NameAr,
    string? NameEn,
    string Slug,
    string? Description,
    string? ImageUrl,
    IReadOnlyList<BreadcrumbLink> Breadcrumb,
    IReadOnlyList<PublicCategoryNode> Children);

public sealed record GetPublicCategoryQuery(string Slug) : IRequest<PublicCategoryDetail?>;

/// <summary>08: GET /search/suggest?q= — products, categories and brands in one answer.</summary>
public sealed record SuggestItem(string Type, string Label, string Slug);

public sealed record SearchSuggestions(IReadOnlyList<SuggestItem> Items);

public sealed record SearchSuggestQuery(string? Q) : IRequest<SearchSuggestions>;
