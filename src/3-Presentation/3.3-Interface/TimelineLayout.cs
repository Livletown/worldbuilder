// TimelineLayout.cs (subset 3.3 Interface)
//
// WHAT: where each thing of the timeline panel goes (0.47.0), worked out
// without drawing anything, so it can be tested:
//   ┌──────────────────────────────────────────────────────────────┐
//   │ [ The old kingdoms (row 0, tall)        ][ Eastmarch rule   ] │  periods
//   │      [ River war (row 1) ]                                    │  sub-periods
//   │ [Hugh ][Robert      ][Henry                ]                  │  rulers row
//   │ ──┬────────┬────▲───┬────────┬────────┬──── 1000  1050  1100  │  axis, ▲ = map dates
//   │   │ [Crossing]  ├──────┤ [Siege of Westhold]                  │  events, in lanes
//   └──────────────────────────────────────────────────────────────┘
// The project owner's picture (a school history frieze) was the model:
// coloured bands above a year axis, boxes of events below it, each
// joined to its date on the axis.
//
// WHY LANES: two events close in time would cover each other; each box
// goes into the first lane (row under the axis) where it fits, so all
// stay readable. The lanes are worked out again at every zoom, since
// boxes keep their size in pixels while years stretch.

using System;
using System.Collections.Generic;
using Avalonia;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The kinds of things drawn on the timeline.</summary>
public enum TimelinePart
{
    /// <summary>A period (a coloured band), made by the author.</summary>
    Period,

    /// <summary>A reign of the rulers row (from the state's functions; not moved here).</summary>
    Reign,

    /// <summary>An event (a box under the axis), made by the author.</summary>
    Event,
}

/// <summary>One thing placed on the timeline.</summary>
/// <param name="Id">The period's or event's ID, or the ruler's character ID.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Area">Its rectangle, in pixels.</param>
/// <param name="Title">The name shown first.</param>
/// <param name="Text">The text shown after it (may be empty).</param>
/// <param name="Colour">Its colour.</param>
/// <param name="AxisFrom">For an event: where it is joined to the axis (x in pixels).</param>
/// <param name="AxisTo">For an event over a span: where its span ends on the axis; otherwise null.</param>
public sealed record TimelineBox(string Id, TimelinePart Kind, Rect Area, string Title, string Text, MapColour Colour, double AxisFrom, double? AxisTo);

/// <summary>Where the timeline's things go for one view and width (see the file header).</summary>
public sealed class TimelineLayout
{
    /// <summary>Height of row 0, the main band of periods.</summary>
    public const double MainRowHeight = 44;

    /// <summary>Height of a sub-period row and of the rulers row.</summary>
    public const double SmallRowHeight = 24;

    /// <summary>Height of the axis with its year numbers.</summary>
    public const double AxisHeight = 34;

    /// <summary>Height of an event box.</summary>
    public const double EventHeight = 22;

    private const double Top = 6;
    private const double Gap = 3;
    private const double LaneGap = 6;
    private const double BoxPadding = 12;

    private readonly List<TimelineBox> boxes = new List<TimelineBox>();

    private TimelineLayout(TimelineView view)
    {
        View = view;
    }

    /// <summary>The view the layout was made for.</summary>
    public TimelineView View { get; }

    /// <summary>Everything placed, periods first, then reigns, then events.</summary>
    public IReadOnlyList<TimelineBox> Boxes => boxes;

    /// <summary>The y of the axis line.</summary>
    public double AxisY { get; private set; }

    /// <summary>The top of the rulers row, or null when there is none.</summary>
    public double? RulersTop { get; private set; }

    /// <summary>The height everything takes.</summary>
    public double Height { get; private set; }

    /// <summary>
    /// Places the periods, the reigns and the events.
    /// </summary>
    /// <param name="timeline">The periods and events.</param>
    /// <param name="reigns">The rulers row (empty for none); a reign with no end runs to the right edge.</param>
    /// <param name="showRulersRow">True to keep a rulers row (even an empty one).</param>
    /// <param name="view">Which years are shown, and how wide a year is.</param>
    /// <param name="width">The panel's width in pixels.</param>
    /// <param name="measure">The width in pixels of a text in the box font.</param>
    /// <returns>The layout.</returns>
    public static TimelineLayout Make(TimelineBook timeline, IReadOnlyList<Reign> reigns, bool showRulersRow, TimelineView view, double width,
        Func<string, double> measure)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(reigns);
        ArgumentNullException.ThrowIfNull(measure);
        TimelineLayout layout = new TimelineLayout(view);
        double y = layout.PlacePeriods(timeline.Periods);
        if (showRulersRow)
        {
            layout.RulersTop = y;
            layout.PlaceReigns(reigns, y, width);
            y += SmallRowHeight + Gap;
        }

        layout.AxisY = y + 8;
        y += AxisHeight;
        layout.Height = layout.PlaceEvents(timeline.Events, y, measure) + 8;
        return layout;
    }

    /// <summary>The thing under a point, the last drawn first (events over bands); null for none.</summary>
    /// <param name="point">The point, in pixels.</param>
    /// <returns>The thing, or null.</returns>
    public TimelineBox? HitTest(Point point)
    {
        for (int i = boxes.Count - 1; i >= 0; i--)
        {
            if (boxes[i].Area.Contains(point))
            {
                return boxes[i];
            }
        }

        return null;
    }

    /// <summary>The top of a period row: row 0 is the main band, rows 1 to 4 under it.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The y in pixels.</returns>
    public static double RowTop(int row)
    {
        return row == 0 ? Top : Top + MainRowHeight + Gap + (row - 1) * (SmallRowHeight + Gap);
    }

    // The bands; returns the y under the lowest row used (row 0 is always kept).
    private double PlacePeriods(IReadOnlyList<TimelinePeriod> periods)
    {
        int lowestRow = 0;
        foreach (TimelinePeriod period in periods)
        {
            double left = View.X(period.Start.Position);
            double right = Math.Max(View.X(period.End.Position), left + 2);  // a period of one instant stays visible
            double height = period.Row == 0 ? MainRowHeight : SmallRowHeight;
            boxes.Add(new TimelineBox(period.Id, TimelinePart.Period, new Rect(left, RowTop(period.Row), right - left, height),
                period.Name, period.Text, period.Colour, left, right));
            lowestRow = Math.Max(lowestRow, period.Row);
        }

        return RowTop(lowestRow) + (lowestRow == 0 ? MainRowHeight : SmallRowHeight) + Gap;
    }

    private void PlaceReigns(IReadOnlyList<Reign> reigns, double top, double width)
    {
        MapColour grey = new MapColour(190, 190, 190);
        foreach (Reign reign in reigns)
        {
            double left = View.X(reign.Start);
            double right = reign.End == null ? Math.Max(width, left + 2) : Math.Max(View.X(reign.End.Value), left + 2);
            boxes.Add(new TimelineBox(reign.RulerId, TimelinePart.Reign, new Rect(left, top, right - left, SmallRowHeight),
                reign.Name, "", reign.Colour ?? grey, left, right));
        }
    }

    // The event boxes, each in the first lane where it touches no other box; returns the y under the last lane.
    private double PlaceEvents(IReadOnlyList<TimelineEvent> events, double top, Func<string, double> measure)
    {
        List<TimelineEvent> ordered = new List<TimelineEvent>(events);
        ordered.Sort((first, second) =>
        {
            int byDate = first.At.Position.CompareTo(second.At.Position);
            return byDate != 0 ? byDate : string.CompareOrdinal(first.Id, second.Id);
        });

        List<double> laneEnds = new List<double>();  // the right edge of the last box of each lane
        foreach (TimelineEvent item in ordered)
        {
            double from = View.X(item.At.Position);
            double? to = item.Until == null ? null : View.X(item.Until.Position);
            double left = to == null ? from - 6 : from;
            double boxWidth = measure(item.Title) + BoxPadding;
            if (to != null)
            {
                boxWidth = Math.Max(boxWidth, to.Value - from);
            }

            int lane = 0;
            while (lane < laneEnds.Count && laneEnds[lane] + LaneGap > left)
            {
                lane++;
            }

            if (lane == laneEnds.Count)
            {
                laneEnds.Add(0);
            }

            laneEnds[lane] = left + boxWidth;
            double boxTop = top + lane * (EventHeight + LaneGap);
            boxes.Add(new TimelineBox(item.Id, TimelinePart.Event, new Rect(left, boxTop, boxWidth, EventHeight), item.Title, item.Text, item.Colour, from, to));
        }

        return top + laneEnds.Count * (EventHeight + LaneGap);
    }
}
