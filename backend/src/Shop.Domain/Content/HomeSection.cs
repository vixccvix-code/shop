using Shop.Domain.Common;

namespace Shop.Domain.Content;

/// <summary>
/// 07 line 252: one block of the homepage. The config is jsonb whose shape depends on the type — see the
/// comments under the table in 07 for each type's keys.
/// </summary>
public sealed class HomeSection : AuditableEntity
{
    public SectionType Type { get; set; }

    public string? TitleAr { get; set; }

    public string? TitleEn { get; set; }

    public string? SeeAllLink { get; set; }

    public string Config { get; set; } = "{}";

    public int SortOrder { get; set; }

    public bool IsVisible { get; set; } = true;

    public DateTimeOffset? StartsAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    public bool IsVisibleAt(DateTimeOffset now) =>
        IsVisible && (StartsAt is null || StartsAt <= now) && (EndsAt is null || EndsAt >= now);
}
