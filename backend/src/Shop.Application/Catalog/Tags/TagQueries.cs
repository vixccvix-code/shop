using MediatR;

namespace Shop.Application.Catalog.Tags;

public sealed record TagItem(Guid Id, string Code, string NameAr, string? NameEn);

public sealed record TagInput(string Code, string NameAr, string? NameEn);

public sealed record TagListQuery : IRequest<IReadOnlyList<TagItem>>;

public sealed record CreateTagCommand(TagInput Tag) : IRequest<TagResult>;

public sealed record UpdateTagCommand(Guid Id, TagInput Tag) : IRequest<TagResult>;

public sealed record DeleteTagCommand(Guid Id) : IRequest<TagResult>;

public sealed record TagResult(Guid? Id, string? ErrorCode)
{
    public static TagResult Done(Guid id) => new(id, null);

    public static TagResult Rejected(string errorCode) => new(null, errorCode);
}
