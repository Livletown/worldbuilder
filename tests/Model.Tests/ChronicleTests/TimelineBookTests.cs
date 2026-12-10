// TimelineBookTests.cs
//
// WHAT: periods, events and the timeline that holds them (subset 1.12):
// checks on names and dates, adding, replacing and removing by ID, and
// the refusal of two entries with the same ID.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class TimelineBookTests
{
    [Fact]
    public void A_period_needs_a_name_an_end_after_its_start_and_a_row_in_range()
    {
        Assert.Throws<ArgumentException>(() => new TimelinePeriod("tp-1", " ", new TimelineDate(10), new TimelineDate(20)));
        Assert.Throws<ArgumentException>(() => new TimelinePeriod("tp-1", "A", new TimelineDate(20), new TimelineDate(10)));
        TimelinePeriod period = new TimelinePeriod("tp-1", "A", new TimelineDate(10), new TimelineDate(10));
        Assert.Throws<ArgumentException>(() => period with { Row = TimelinePeriod.MaxRow + 1 });
        Assert.Equal(2, (period with { Row = 2 }).Row);
    }

    [Fact]
    public void An_event_is_at_a_date_or_over_a_span()
    {
        TimelineEvent at = new TimelineEvent("te-1", "Battle", new TimelineDate(1066, 10, 14));
        Assert.False(at.IsSpan);
        Assert.Equal("14/10/1066", at.DatesInWords);
        TimelineEvent span = at.WithDates(new TimelineDate(1066), new TimelineDate(1070));
        Assert.True(span.IsSpan);
        Assert.Equal("1066 - 1070", span.DatesInWords);
        Assert.Throws<ArgumentException>(() => new TimelineEvent("te-1", "Battle", new TimelineDate(10), new TimelineDate(9)));
        Assert.Throws<ArgumentException>(() => new TimelineEvent("te-1", "", new TimelineDate(10)));
    }

    [Fact]
    public void Entries_are_added_replaced_and_removed_by_id()
    {
        TimelinePeriod period = new TimelinePeriod(TimelineBook.NewPeriodId(), "A", new TimelineDate(1), new TimelineDate(5));
        TimelineEvent item = new TimelineEvent(TimelineBook.NewEventId(), "B", new TimelineDate(3));
        Assert.StartsWith("tp-", period.Id, StringComparison.Ordinal);
        Assert.StartsWith("te-", item.Id, StringComparison.Ordinal);

        TimelineBook book = TimelineBook.Empty.WithPeriod(period).WithEvent(item).WithRulersOf("st-1");
        Assert.False(book.IsEmpty);
        Assert.Equal("st-1", book.RulersStateId);
        book = book.WithPeriod(period.WithDates(new TimelineDate(2), new TimelineDate(6)));
        Assert.Single(book.Periods);
        Assert.Equal(new TimelineDate(2), book.FindPeriod(period.Id)!.Start);

        book = book.Without(item.Id).Without(period.Id).WithRulersOf(null);
        Assert.True(book.IsEmpty);
        Assert.Null(book.FindEvent(item.Id));
    }

    [Fact]
    public void Two_entries_with_the_same_id_are_refused()
    {
        TimelineEvent first = new TimelineEvent("te-1", "A", new TimelineDate(1));
        TimelineEvent second = new TimelineEvent("te-1", "B", new TimelineDate(2));
        Assert.Throws<ArgumentException>(() => new TimelineBook(new List<TimelinePeriod>(), new[] { first, second }, null));
    }
}
