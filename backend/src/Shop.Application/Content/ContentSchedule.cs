namespace Shop.Application.Content;

/// <summary>
/// T306: the dates on a banner or a section decide when it is live. GET /home already filters by date on
/// every read, so the scheduled part is noticing the moment a window opens or closes and telling the
/// storefront to revalidate, rather than flipping a flag that would then be a second source of truth.
/// </summary>
public static class ContentSchedule
{
    /// <summary>True when any window boundary falls inside (previous, now], so this tick changed something.</summary>
    public static bool AnyBoundaryCrossed(
        IEnumerable<(DateTimeOffset? StartsAt, DateTimeOffset? EndsAt)> windows,
        DateTimeOffset previous,
        DateTimeOffset now) =>
        windows.Any(window => Crossed(window.StartsAt, previous, now) || Crossed(window.EndsAt, previous, now));

    private static bool Crossed(DateTimeOffset? boundary, DateTimeOffset previous, DateTimeOffset now) =>
        boundary is { } value && value > previous && value <= now;
}
