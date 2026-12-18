using MediatR;
using Shop.Application.Common.Interfaces;
using Shop.Domain.Catalog;

namespace Shop.Application.Catalog.Tags;

public sealed class TagListQueryHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<TagListQuery, IReadOnlyList<TagItem>>
{
    public async Task<IReadOnlyList<TagItem>> Handle(TagListQuery request, CancellationToken cancellationToken) =>
        (await catalog.TagsAsync(cancellationToken))
            .OrderBy(tag => tag.Code, StringComparer.Ordinal)
            .Select(tag => new TagItem(tag.Id, tag.Code, tag.NameAr, tag.NameEn))
            .ToList();
}

public sealed class CreateTagCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<CreateTagCommand, TagResult>
{
    public async Task<TagResult> Handle(CreateTagCommand request, CancellationToken cancellationToken)
    {
        if (await catalog.TagCodeExistsAsync(request.Tag.Code.Trim(), null, cancellationToken))
        {
            return TagResult.Rejected("tag.code_taken");
        }

        var now = DateTimeOffset.UtcNow;
        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Code = request.Tag.Code.Trim(),
            NameAr = request.Tag.NameAr.Trim(),
            NameEn = string.IsNullOrWhiteSpace(request.Tag.NameEn) ? null : request.Tag.NameEn.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        await catalog.AddTagAsync(tag, cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);

        return TagResult.Done(tag.Id);
    }
}

public sealed class UpdateTagCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<UpdateTagCommand, TagResult>
{
    public async Task<TagResult> Handle(UpdateTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await catalog.FindTagAsync(request.Id, cancellationToken);

        if (tag is null)
        {
            return TagResult.Rejected("tag.not_found");
        }

        if (await catalog.TagCodeExistsAsync(request.Tag.Code.Trim(), tag.Id, cancellationToken))
        {
            return TagResult.Rejected("tag.code_taken");
        }

        tag.Code = request.Tag.Code.Trim();
        tag.NameAr = request.Tag.NameAr.Trim();
        tag.NameEn = string.IsNullOrWhiteSpace(request.Tag.NameEn) ? null : request.Tag.NameEn.Trim();
        tag.UpdatedAt = DateTimeOffset.UtcNow;

        await catalog.SaveChangesAsync(cancellationToken);

        return TagResult.Done(tag.Id);
    }
}

public sealed class DeleteTagCommandHandler(ICatalogStructureRepository catalog)
    : IRequestHandler<DeleteTagCommand, TagResult>
{
    public async Task<TagResult> Handle(DeleteTagCommand request, CancellationToken cancellationToken)
    {
        var tag = await catalog.FindTagAsync(request.Id, cancellationToken);

        if (tag is null)
        {
            return TagResult.Rejected("tag.not_found");
        }

        // 07's tags table has no is_deleted column, so a tag is removed for real.
        await catalog.RemoveTagAsync(tag, cancellationToken);
        await catalog.SaveChangesAsync(cancellationToken);

        return TagResult.Done(tag.Id);
    }
}
