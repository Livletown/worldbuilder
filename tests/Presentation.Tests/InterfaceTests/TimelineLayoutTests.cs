// TimelineLayoutTests.cs
//
// WHAT: the arithmetic of the timeline panel without a window (0.47.0):
// years to pixels and back, zoom around the mouse, the step of the year
// numbers, fitting years into a width (TimelineView.cs); periods in their
// rows, the rulers row, events in lanes that never cover each other, and
// finding what is under the mouse (TimelineLayout.cs); the checks of the
// forms (TimelineDraft.cs).

using System.Collections.Generic;
using Avalonia;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class TimelineLayoutTests
{
    private static double TenPixelsPerLetter(string text)
    {
        return text.Length * 10;
    }

    [Fact]
    public void Years_become_pixels_and_back_and_zoom_keeps_the_mouse_place()
    {
        TimelineView view = new TimelineView(1000, 2);
        Assert.Equal(100, view.X(1050));
        Assert.Equal(1050, view.PositionAt(100));
        TimelineView zoomed = view.Zoomed(4, 100);
        Assert.Equal(8, zoomed.PixelsPerYear);
        Assert.Equal(1050, zoomed.PositionAt(100), 6);
        Assert.Equal(990, view.Panned(20).FirstYear);  // dragged 20 pixels to the right: earlier years come in
        Assert.Equal(TimelineView.MaxPixelsPerYear, view.Zoomed(1e9, 0).PixelsPerYear);
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(20, 5)]
    [InlineData(2, 50)]
    [InlineData(0.5, 200)]
    public void Year_numbers_are_at_least_seventy_pixels_apart(double pixelsPerYear, long step)
    {
        Assert.Equal(step, new TimelineView(0, pixelsPerYear).YearStep());
    }

    [Fact]
    public void Fit_shows_every_place_with_a_margin()
    {
        TimelineView view = TimelineView.Fit(new double[] { 1000, 1200 }, 1100);
        Assert.InRange(view.X(1000), 1, 100);
        Assert.InRange(view.X(1200), 1000, 1099);
        TimelineView empty = TimelineView.Fit(new double[0], 1000);
        Assert.InRange(empty.X(50), 499, 501);
    }

    [Fact]
    public void Periods_go_in_their_rows_and_the_rulers_row_comes_before_the_axis()
    {
        TimelineBook book = TimelineBook.Empty
            .WithPeriod(new TimelinePeriod("tp-1", "Era", new TimelineDate(0), new TimelineDate(100)))
            .WithPeriod(new TimelinePeriod("tp-2", "Sub", new TimelineDate(10), new TimelineDate(20)) { Row = 2 });
        List<Reign> reigns = new List<Reign> { new Reign("ch-1", "Hugh", 5, null, null) };
        TimelineLayout layout = TimelineLayout.Make(book, reigns, true, new TimelineView(0, 10), 2000, TenPixelsPerLetter);

        Assert.Equal(new Rect(0, TimelineLayout.RowTop(0), 1000, TimelineLayout.MainRowHeight), layout.Boxes[0].Area);
        Assert.Equal(TimelineLayout.RowTop(2), layout.Boxes[1].Area.Top);
        TimelineBox reign = layout.Boxes[2];
        Assert.Equal(TimelinePart.Reign, reign.Kind);
        Assert.Equal(2000, reign.Area.Right);  // still reigning: to the right edge
        Assert.True(layout.RulersTop > layout.Boxes[1].Area.Bottom);
        Assert.True(layout.AxisY > reign.Area.Bottom);
    }

    [Fact]
    public void Events_close_in_time_go_in_separate_lanes()
    {
        TimelineBook book = TimelineBook.Empty
            .WithEvent(new TimelineEvent("te-1", "Battle", new TimelineDate(10)))
            .WithEvent(new TimelineEvent("te-2", "Treaty", new TimelineDate(12)))
            .WithEvent(new TimelineEvent("te-3", "Flood", new TimelineDate(80), new TimelineDate(90)));
        TimelineLayout layout = TimelineLayout.Make(book, new List<Reign>(), false, new TimelineView(0, 10), 1000, TenPixelsPerLetter);

        Assert.Null(layout.RulersTop);
        TimelineBox battle = layout.Boxes[0];
        TimelineBox treaty = layout.Boxes[1];
        TimelineBox flood = layout.Boxes[2];
        Assert.False(battle.Area.Intersects(treaty.Area));
        Assert.True(treaty.Area.Top > battle.Area.Top);
        Assert.Equal(battle.Area.Top, flood.Area.Top);  // far away: back in the first lane
        Assert.Equal(800, flood.AxisFrom);
        Assert.Equal(900, flood.AxisTo);
        Assert.Equal(100, flood.Area.Width);  // a span is at least as wide as its years
        Assert.Equal("te-2", layout.HitTest(treaty.Area.Center)!.Id);
        Assert.Null(layout.HitTest(new Point(500, layout.AxisY)));
        Assert.True(layout.Height > treaty.Area.Bottom);
    }

    [Fact]
    public void The_forms_check_names_dates_and_colours()
    {
        TimelineDraft period = new TimelineDraft(TimelineFormKind.Period) { Name = "Era", StartText = "1/1800", EndText = "1799" };
        Assert.Equal("The end must not be before the start.", period.CheckPeriod("tp-1", ExtraFields.None, out _));
        period.EndText = "18/5/1804";
        period.Row = 3;
        Assert.Null(period.CheckPeriod("tp-1", ExtraFields.None, out TimelinePeriod? made));
        Assert.Equal(3, made!.Row);
        Assert.Equal(new TimelineDate(1804, 5, 18), made.End);

        TimelineDraft at = new TimelineDraft(TimelineFormKind.EventAt) { Name = "Battle", StartText = "May 1804" };
        Assert.StartsWith("The date must be", at.CheckEvent("te-1", ExtraFields.None, out _));
        at.StartText = "5/1804";
        at.EndText = "1700";  // ignored: an event at one date has no end
        Assert.Null(at.CheckEvent("te-1", ExtraFields.None, out TimelineEvent? battle));
        Assert.False(battle!.IsSpan);

        TimelineDraft span = TimelineDraft.From(new TimelineEvent("te-2", "Siege", new TimelineDate(1), new TimelineDate(3)));
        Assert.Equal(TimelineFormKind.EventSpan, span.Kind);
        span.ColourText = "red";
        Assert.StartsWith("The colour", span.CheckEvent("te-2", ExtraFields.None, out _));
        span.Name = " ";
        Assert.Equal("Please write a title.", span.CheckEvent("te-2", ExtraFields.None, out _));
    }
}
