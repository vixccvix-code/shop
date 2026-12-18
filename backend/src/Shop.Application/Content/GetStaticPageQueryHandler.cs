using MediatR;
using Shop.Application.Common.Interfaces;

namespace Shop.Application.Content;

public sealed class GetStaticPageQueryHandler(IStaticPageReader pages)
    : IRequestHandler<GetStaticPageQuery, StaticPageView?>
{
    public async Task<StaticPageView?> Handle(GetStaticPageQuery request, CancellationToken cancellationToken)
    {
        var page = await pages.FindPublishedAsync(request.Slug, cancellationToken);

        return page is null
            ? null
            : new StaticPageView(page.Id, page.Slug, page.TitleAr, page.TitleEn, page.ContentAr, page.ContentEn, page.UpdatedAt);
    }
}
