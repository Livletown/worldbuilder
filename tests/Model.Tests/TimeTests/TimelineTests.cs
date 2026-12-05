// TimelineTests.cs
//
// WHAT: the history's dates (step 9, subset 1.4): always sorted by their
// number, never two with the same number, and moved to their new place
// when their number changes.

using System;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class TimelineTests
{
    [Fact]
    public void Dates_are_kept_sorted_by_number_whatever_the_order_they_are_added_in()
    {
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-c", "Year 1204", 1204),
            new HistoryDate("dt-a", "Founding", -250),
            new HistoryDate("dt-b", "Year 1066", 1066.5),
        });

        Assert.Equal(new[] { "dt-a", "dt-b", "dt-c" }, Ids(timeline));
        Assert.Equal("dt-b", timeline.Next("dt-a")!.Id);
        Assert.Null(timeline.Next("dt-c"));
        Assert.Equal("dt-b", timeline.Previous("dt-c")!.Id);
        Assert.Null(timeline.Previous("dt-a"));
        Assert.Equal(1, timeline.IndexOf("dt-b"));
        Assert.Equal(-1, timeline.IndexOf("dt-unknown"));
    }

    [Fact]
    public void Two_dates_cannot_share_a_number_or_an_ID()
    {
        Timeline timeline = Timeline.Empty.WithDate(new HistoryDate("dt-a", "Year 1066", 1066));

        Assert.Throws<ArgumentException>(() => timeline.WithDate(new HistoryDate("dt-b", "Also 1066", 1066)));
        Assert.Throws<ArgumentException>(() => timeline.WithDate(new HistoryDate("dt-a", "Other", 1)));
    }

    [Fact]
    public void A_changed_number_moves_the_date_and_the_old_timeline_is_unchanged()
    {
        Timeline before = Timeline.From(new[] { new HistoryDate("dt-a", "A", 1), new HistoryDate("dt-b", "B", 2) });

        Timeline after = before.WithChangedDate(before.Find("dt-a")!.With("A, later", 3));

        Assert.Equal(new[] { "dt-b", "dt-a" }, Ids(after));
        Assert.Equal("A, later", after.Find("dt-a")!.Label);
        Assert.Equal(new[] { "dt-a", "dt-b" }, Ids(before));

        // Keeping its own number is fine; taking another date's number is not.
        Assert.Equal("A2", before.WithChangedDate(new HistoryDate("dt-a", "A2", 1)).Find("dt-a")!.Label);
        Assert.Throws<ArgumentException>(() => before.WithChangedDate(new HistoryDate("dt-a", "A", 2)));
        Assert.Equal(new[] { "dt-b" }, Ids(before.WithoutDate("dt-a")));
        Assert.Same(before, before.WithoutDate("dt-unknown"));
    }

    [Fact]
    public void A_date_needs_a_label_and_a_finite_number()
    {
        Assert.Throws<ArgumentException>(() => new HistoryDate("dt-a", "  ", 1));
        Assert.Throws<ArgumentException>(() => new HistoryDate("dt-a", "A", double.NaN));
        Assert.Throws<ArgumentException>(() => new HistoryDate("dt-a", "A", double.PositiveInfinity));
        Assert.Throws<ArgumentException>(() => new HistoryDate("", "A", 1));
    }

    private static string[] Ids(Timeline timeline)
    {
        string[] ids = new string[timeline.Dates.Count];
        for (int i = 0; i < ids.Length; i++)
        {
            ids[i] = timeline.Dates[i].Id;
        }

        return ids;
    }
}
