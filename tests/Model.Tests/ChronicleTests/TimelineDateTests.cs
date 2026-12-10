// TimelineDateTests.cs
//
// WHAT: dates of the timeline (subset 1.12, TimelineDate.cs): a year, a
// month of a year or a day; their place on the axis, how they are written
// (d/m/y) and read back, and the nearest date to a place on the axis.
// WHY: the owner asked for events "at d/m/y (or m/y or y)".

using System;
using Worldbuilder.Model.Chronicle;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class TimelineDateTests
{
    [Fact]
    public void A_date_is_written_day_month_year_with_only_the_parts_it_has()
    {
        Assert.Equal("18/5/1804", new TimelineDate(1804, 5, 18).ToString());
        Assert.Equal("5/1804", new TimelineDate(1804, 5).ToString());
        Assert.Equal("1804", new TimelineDate(1804).ToString());
        Assert.Equal("-50", new TimelineDate(-50).ToString());
    }

    [Fact]
    public void The_place_on_the_axis_grows_with_months_and_days()
    {
        Assert.Equal(1804.0, new TimelineDate(1804).Position);
        Assert.Equal(1804.0, new TimelineDate(1804, 1, 1).Position);
        Assert.Equal(1804.5, new TimelineDate(1804, 7).Position);
        Assert.True(new TimelineDate(1804, 12, 31).Position < 1805.0);
        Assert.True(new TimelineDate(1804, 5, 18).Position > new TimelineDate(1804, 5).Position);
    }

    [Theory]
    [InlineData(1804, 13, null)]
    [InlineData(1804, 0, null)]
    [InlineData(1804, 5, 32)]
    [InlineData(1804, null, 3)]
    [InlineData(TimelineDate.MaxYear + 1, null, null)]
    public void Impossible_dates_are_refused(int year, int? month, int? day)
    {
        Assert.Throws<ArgumentException>(() => new TimelineDate(year, month, day));
    }

    [Theory]
    [InlineData("18/5/1804", "18/5/1804")]
    [InlineData(" 18 . 5 . 1804 ", "18/5/1804")]
    [InlineData("5/1804", "5/1804")]
    [InlineData("1804", "1804")]
    [InlineData("-50", "-50")]
    [InlineData("1/1/-3", "1/1/-3")]
    public void Typed_dates_are_read(string typed, string expected)
    {
        Assert.True(TimelineDate.TryParse(typed, out TimelineDate? date));
        Assert.Equal(expected, date!.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("May 1804")]
    [InlineData("32/5/1804")]
    [InlineData("13/1804")]
    [InlineData("1/2/3/4")]
    [InlineData("-1/1804")]
    [InlineData("2000000000")]
    public void Wrong_typed_dates_are_refused(string? typed)
    {
        Assert.False(TimelineDate.TryParse(typed, out TimelineDate? date));
        Assert.Null(date);
    }

    [Fact]
    public void The_nearest_date_has_the_precision_asked()
    {
        Assert.Equal(new TimelineDate(1805), TimelineDate.Nearest(1804.6, false, false));
        Assert.Equal(new TimelineDate(1804, 7), TimelineDate.Nearest(1804.5, true, false));
        Assert.Equal(new TimelineDate(1804, 1, 1), TimelineDate.Nearest(1804.0001, true, true));
        Assert.Equal(new TimelineDate(-1, 12), TimelineDate.Nearest(-0.06, true, false));
        Assert.Equal(new TimelineDate(TimelineDate.MaxYear, 1), TimelineDate.Nearest(5e9, true, false));  // never past the years allowed
        TimelineDate day = new TimelineDate(1804, 5, 18);
        Assert.Equal(day, TimelineDate.Nearest(day.Position, true, true));
    }
}
