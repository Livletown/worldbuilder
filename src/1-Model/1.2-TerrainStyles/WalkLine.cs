// WalkLine.cs
//
// WHAT: the small pieces the walk styles (step 6c) are built from:
//  - LocalStep: a corner of a walk, written as "Along km along the line
//    followed, Side km to its right";
//  - WalkPoint: a map position plus its anchor (its distance along the
//    user's guide) and whether it belongs to a fjord;
//  - WalkRuler: a line of WalkPoints seen as a ruler, which turns
//    LocalSteps back into map positions.
//
// WHY: each layer is first walked as if the line it follows were straight
// (along/side), then bent onto the real line. The big layer is bent onto
// the guide, the small layer onto the big layer. The anchor is carried
// through every step so CrossingRepair (which pulls a crossing back toward
// the guide) still knows where each position belongs.
//
// Sides: Side > 0 is on the RIGHT of the line followed (y points down on
// the map, as on screen), the same convention as GuideFrame.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>One corner of a walk, relative to the line it follows. Example: (120, -8) is 120 km along, 8 km to the left.</summary>
/// <param name="Along">Distance along the followed line.</param>
/// <param name="Side">Sideways distance; positive is to the right.</param>
/// <param name="InFjord">True for the corners of a fjord (the small layer leaves them alone).</param>
public readonly record struct LocalStep(double Along, double Side, bool InFjord = false);

/// <summary>A map position with its anchor on the guide (see the file header).</summary>
/// <param name="X">Map X.</param>
/// <param name="Y">Map Y.</param>
/// <param name="Anchor">Distance along the user's guide this position belongs to.</param>
/// <param name="InFjord">True for the corners of a fjord.</param>
public readonly record struct WalkPoint(double X, double Y, double Anchor, bool InFjord = false);

/// <summary>A line of <see cref="WalkPoint"/>s used as a ruler (see the file header).</summary>
public sealed class WalkRuler
{
    private readonly List<WalkPoint> points;
    private readonly double[] distances;

    /// <summary>Creates the ruler.</summary>
    /// <param name="points">At least 2 points. The list is not copied: do not change it afterwards.</param>
    public WalkRuler(List<WalkPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2)
        {
            throw new ArgumentException("A ruler needs at least 2 points.", nameof(points));
        }

        this.points = points;
        distances = new double[points.Count];
        for (int i = 1; i < points.Count; i++)
        {
            distances[i] = distances[i - 1] + Distance(points[i - 1], points[i]);
        }
    }

    /// <summary>Total length of the line.</summary>
    public double Length
    {
        get { return distances[distances.Length - 1]; }
    }

    /// <summary>The point at a distance along the line (position and anchor are interpolated).</summary>
    /// <param name="s">Distance along the line; clamped to 0 .. Length.</param>
    /// <returns>The point.</returns>
    public WalkPoint At(double s)
    {
        s = PlainMath.Clamp(s, 0, Length);

        // Binary search for the segment that holds s.
        int low = 0;
        int high = distances.Length - 1;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (distances[middle] <= s)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        double segment = distances[high] - distances[low];
        double f = segment > 0 ? (s - distances[low]) / segment : 0;
        WalkPoint a = points[low];
        WalkPoint b = points[high];
        return new WalkPoint(a.X + (f * (b.X - a.X)), a.Y + (f * (b.Y - a.Y)), a.Anchor + (f * (b.Anchor - a.Anchor)));
    }

    /// <summary>
    /// Turns walk corners into map points. The sideways direction at each
    /// place is averaged over "window" km before and after it, so a sharp
    /// corner of the followed line does not fold the walk over itself.
    /// </summary>
    /// <param name="steps">The corners, in order.</param>
    /// <param name="window">Averaging distance, in km (more than 0).</param>
    /// <returns>The map points, one per corner.</returns>
    public List<WalkPoint> Bend(IReadOnlyList<LocalStep> steps, double window)
    {
        ArgumentNullException.ThrowIfNull(steps);
        List<WalkPoint> result = new List<WalkPoint>(steps.Count);
        foreach (LocalStep step in steps)
        {
            WalkPoint place = At(step.Along);
            WalkPoint before = At(step.Along - window);
            WalkPoint after = At(step.Along + window);
            double dx = after.X - before.X;
            double dy = after.Y - before.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length > 0)
            {
                dx /= length;
                dy /= length;
            }

            // Right of the direction (dx, dy) with y pointing down: (-dy, dx).
            result.Add(new WalkPoint(place.X - (dy * step.Side), place.Y + (dx * step.Side), place.Anchor, step.InFjord));
        }

        return result;
    }

    /// <summary>Distance between two points.</summary>
    /// <param name="a">First point.</param>
    /// <param name="b">Second point.</param>
    /// <returns>The straight-line distance.</returns>
    public static double Distance(WalkPoint a, WalkPoint b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>Copies a guide into walk points, each anchored at its own distance along the guide.</summary>
    /// <param name="guide">The guide.</param>
    /// <returns>The points.</returns>
    public static List<WalkPoint> FromGuide(IReadOnlyList<Position> guide)
    {
        ArgumentNullException.ThrowIfNull(guide);
        List<WalkPoint> result = new List<WalkPoint>(guide.Count);
        double s = 0;
        for (int i = 0; i < guide.Count; i++)
        {
            if (i > 0)
            {
                s += SegmentMath.Distance(guide[i - 1], guide[i]);
            }

            result.Add(new WalkPoint(guide[i].X, guide[i].Y, s));
        }

        return result;
    }
}
