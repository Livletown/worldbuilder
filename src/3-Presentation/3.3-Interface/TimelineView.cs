// TimelineView.cs (subset 3.3 Interface)
//
// WHAT: which years the timeline panel shows (0.47.0): the year at the
// left edge and how many pixels one year takes; turning a year into a
// place in pixels and back; zooming around a point; fitting a span of
// years into a width; the step between the year numbers of the axis; and
// how precise a dragged date is at this zoom (a year, a month, a day).
//
// WHY A SEPARATE RECORD: the drawing, the mouse and the tests all need
// the same arithmetic; kept in one small place, it cannot drift apart.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Presentation.Interface;

/// <summary>
/// The years shown by the timeline panel (see the file header).
/// Example: <c>new TimelineView(1000, 2).X(1050)</c> gives 100 (pixels).
/// </summary>
/// <param name="FirstYear">The place on the axis at the left edge (1000.5 is the middle of year 1000).</param>
/// <param name="PixelsPerYear">How wide one year is, in pixels.</param>
public sealed record TimelineView(double FirstYear, double PixelsPerYear)
{
    /// <summary>The narrowest a year may be (about 50,000 years across a screen).</summary>
    public const double MinPixelsPerYear = 0.02;

    /// <summary>The widest a year may be (a day is then about 50 pixels).</summary>
    public const double MaxPixelsPerYear = 20000;

    // The steps between year numbers: 1, 2, 5, 10, 20, 50... (the usual "nice" steps of chart axes).
    private static readonly int[] NiceSteps = { 1, 2, 5 };

    /// <summary>The place in pixels of a place on the axis.</summary>
    /// <param name="position">A place on the axis (a year, with months and days as fractions).</param>
    /// <returns>The x in pixels from the left edge.</returns>
    public double X(double position)
    {
        return (position - FirstYear) * PixelsPerYear;
    }

    /// <summary>The place on the axis at an x in pixels.</summary>
    /// <param name="x">The x in pixels from the left edge.</param>
    /// <returns>The place on the axis.</returns>
    public double PositionAt(double x)
    {
        return FirstYear + x / PixelsPerYear;
    }

    /// <summary>The view zoomed by a factor, the place under <paramref name="x"/> staying where it is.</summary>
    /// <param name="factor">Above 1 to zoom in (years wider), below 1 to zoom out.</param>
    /// <param name="x">The x in pixels that must not move (the mouse).</param>
    /// <returns>The new view.</returns>
    public TimelineView Zoomed(double factor, double x)
    {
        double kept = PositionAt(x);
        double pixels = Math.Clamp(PixelsPerYear * factor, MinPixelsPerYear, MaxPixelsPerYear);
        return new TimelineView(Limited(kept - x / pixels), pixels);
    }

    /// <summary>The view moved sideways by some pixels (dragging the background).</summary>
    /// <param name="pixels">Positive to show earlier years (the timeline follows the mouse to the right).</param>
    /// <returns>The new view.</returns>
    public TimelineView Panned(double pixels)
    {
        return this with { FirstYear = Limited(FirstYear - pixels / PixelsPerYear) };
    }

    // The left edge stays within the years a date may have (TimelineDate.MaxYear), so the
    // axis arithmetic never reaches numbers too large for whole numbers or exact fractions.
    private static double Limited(double firstYear)
    {
        return Math.Clamp(firstYear, -2.0 * Worldbuilder.Model.Chronicle.TimelineDate.MaxYear, 2.0 * Worldbuilder.Model.Chronicle.TimelineDate.MaxYear);
    }

    /// <summary>A view showing every given place, with a margin on both sides.</summary>
    /// <param name="positions">Places on the axis (periods' and events' dates, map dates); a default span when empty.</param>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The view.</returns>
    public static TimelineView Fit(IEnumerable<double> positions, double width)
    {
        ArgumentNullException.ThrowIfNull(positions);
        double first = double.PositiveInfinity;
        double last = double.NegativeInfinity;
        foreach (double position in positions)
        {
            first = Math.Min(first, position);
            last = Math.Max(last, position);
        }

        if (double.IsInfinity(first))
        {
            first = 0;  // nothing yet: the years 0 to 100
            last = 100;
        }

        double span = Math.Max(last - first, 10);  // a single date still shows ten years around it
        double margin = span * 0.05;
        double pixels = Math.Clamp(Math.Max(width, 100) / (span + 2 * margin), MinPixelsPerYear, MaxPixelsPerYear);
        double middle = (first + last) / 2;
        return new TimelineView(middle - Math.Max(width, 100) / pixels / 2, pixels);
    }

    /// <summary>
    /// The number of years between two year numbers on the axis: the
    /// smallest of 1, 2, 5, 10, 20, 50, 100... that leaves at least 70 pixels.
    /// </summary>
    /// <returns>The step, in years.</returns>
    public long YearStep()
    {
        long power = 1;
        while (true)
        {
            foreach (int nice in NiceSteps)
            {
                long step = nice * power;
                if (step * PixelsPerYear >= 70 || step >= 1_000_000_000L)
                {
                    return step;
                }
            }

            power *= 10;
        }
    }

    /// <summary>True when months are wide enough to be marked on the axis and dragged to.</summary>
    public bool ShowsMonths => PixelsPerYear / 12 >= 24;

    /// <summary>True when days are wide enough to be dragged to.</summary>
    public bool ShowsDays => PixelsPerYear / (12 * 31) >= 8;
}
