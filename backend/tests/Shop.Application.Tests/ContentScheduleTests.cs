using Shop.Application.Content;

namespace Shop.Application.Tests;

/// <summary>T306: the boundary test the scheduled worker is built on.</summary>
public sealed class ContentScheduleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Previous = Now.AddMinutes(-1);

    [Fact]
    public void A_window_that_opens_inside_the_tick_counts()
    {
        var windows = new (DateTimeOffset?, DateTimeOffset?)[] { (Now.AddSeconds(-30), null) };

        Assert.True(ContentSchedule.AnyBoundaryCrossed(windows, Previous, Now));
    }

    [Fact]
    public void A_window_that_closed_inside_the_tick_counts()
    {
        var windows = new (DateTimeOffset?, DateTimeOffset?)[] { (null, Now.AddSeconds(-10)) };

        Assert.True(ContentSchedule.AnyBoundaryCrossed(windows, Previous, Now));
    }

    [Fact]
    public void A_window_that_is_still_in_the_future_does_not()
    {
        var windows = new (DateTimeOffset?, DateTimeOffset?)[] { (Now.AddHours(2), Now.AddHours(3)) };

        Assert.False(ContentSchedule.AnyBoundaryCrossed(windows, Previous, Now));
    }

    [Fact]
    public void A_window_with_no_dates_never_counts()
    {
        var windows = new (DateTimeOffset?, DateTimeOffset?)[] { (null, null) };

        Assert.False(ContentSchedule.AnyBoundaryCrossed(windows, Previous, Now));
    }

    [Fact]
    public void A_boundary_exactly_at_the_previous_tick_does_not_count_twice()
    {
        var windows = new (DateTimeOffset?, DateTimeOffset?)[] { (Previous, null) };

        Assert.False(ContentSchedule.AnyBoundaryCrossed(windows, Previous, Now));
    }
}
