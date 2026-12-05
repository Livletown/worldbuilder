// PolygonMath.cs
//
// WHAT: three calculations on closed outlines (polygons), each written as a
// list of positions where the last one connects back to the first:
//   - the signed area (positive or negative depending on the walking direction);
//   - whether a position lies inside an outline with holes;
//   - a position surely inside an outline with holes.
//
// WHY: provinces are found as closed walks along borders (FaceFinder.cs).
// The sign of the area tells an area's outer edge from the outside edge of an
// island; "inside" finds which province a click or a new area lies in.
//
// Plain arithmetic only (CLAUDE.md rule 7).
// Sources: the area is the "shoelace formula" (Gauss's area formula, in any
// surveying or computational-geometry text); the inside test is the
// even-odd ray-crossing rule as written by W. R. Franklin ("PNPOLY",
// 1970s, https://wrfranklin.org/Research/Short_Notes/pnpoly.html).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Area, inside test and inner position for closed outlines (see the file header).</summary>
public static class PolygonMath
{
    /// <summary>
    /// Twice the signed area of a closed outline (the shoelace sum). Its
    /// sign depends on the walking direction. With this app's coordinates
    /// (Y grows downwards) a positive value means clockwise on screen.
    /// </summary>
    /// <param name="outline">The positions; the last connects back to the first.</param>
    /// <returns>Twice the signed area. Example: (0,0), (2,0), (2,2), (0,2) gives 8.</returns>
    public static double TwiceSignedArea(IReadOnlyList<Position> outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        double sum = 0;
        for (int i = 0; i < outline.Count; i++)
        {
            Position a = outline[i];
            Position b = outline[(i + 1) % outline.Count];
            sum += a.X * b.Y - b.X * a.Y;
        }

        return sum;
    }

    /// <summary>
    /// True when a position lies inside an area made of an outer outline and
    /// holes. "Even-odd" rule: a ray going to the right from the position
    /// crosses the outlines an odd number of times exactly when it is inside.
    /// A position exactly on an outline may count as inside or outside.
    /// </summary>
    /// <param name="outlines">The outer outline and its holes, in any order.</param>
    /// <param name="where">The position to test.</param>
    /// <returns>True if inside. Example: (1,1) is inside the square (0,0)-(2,2).</returns>
    public static bool Contains(IEnumerable<IReadOnlyList<Position>> outlines, Position where)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        bool inside = false;
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                Position a = outline[i];
                Position b = outline[j];
                // Does edge a-b straddle the horizontal line through "where",
                // and is the crossing to the right of "where"?
                if ((a.Y > where.Y) != (b.Y > where.Y))
                {
                    double crossingX = a.X + (where.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                    if (where.X < crossingX)
                    {
                        inside = !inside;
                    }
                }
            }
        }

        return inside;
    }

    /// <summary>
    /// Finds a position well inside an area with holes, away from its edges
    /// where possible. Method: a few horizontal lines are drawn across the
    /// area, at heights where no corner lies; on each, the pieces inside the
    /// area are found; the middle of the longest piece is returned.
    /// </summary>
    /// <param name="outlines">The outer outline and its holes.</param>
    /// <returns>A position inside, or null when the area has no inside (zero area).</returns>
    public static Position? InnerPosition(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        List<double> heights = CornerHeights(outlines);
        if (heights.Count < 2)
        {
            return null;
        }

        // Eight scan heights spread over the area: the gaps between corner
        // heights that contain 1/9, 2/9 ... 8/9 of the way down.
        double top = heights[0];
        double bottom = heights[heights.Count - 1];
        Position? best = null;
        double bestWidth = 0;
        for (int k = 1; k <= 8; k++)
        {
            double target = top + (bottom - top) * k / 9;
            int gap = 0;
            while (gap + 2 < heights.Count && heights[gap + 1] <= target)
            {
                gap++;
            }

            double y = (heights[gap] + heights[gap + 1]) / 2;
            List<double> crossings = CrossingsAt(outlines, y);
            for (int i = 0; i + 1 < crossings.Count; i += 2)
            {
                double width = crossings[i + 1] - crossings[i];
                if (width > bestWidth)
                {
                    bestWidth = width;
                    best = new Position((crossings[i] + crossings[i + 1]) / 2, y);
                }
            }
        }

        return best;
    }

    // The distinct Y values of all corners, sorted from top to bottom.
    private static List<double> CornerHeights(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        List<double> heights = new List<double>();
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            foreach (Position corner in outline)
            {
                heights.Add(corner.Y);
            }
        }

        heights.Sort();
        List<double> distinct = new List<double>();
        foreach (double height in heights)
        {
            if (distinct.Count == 0 || distinct[distinct.Count - 1] != height)
            {
                distinct.Add(height);
            }
        }

        return distinct;
    }

    // The X values where the horizontal line at height y crosses the
    // outlines, sorted. No corner lies at this height, so every crossing is a
    // clean one, and by the even-odd rule the pieces between crossings 0-1,
    // 2-3, 4-5... are inside.
    private static List<double> CrossingsAt(IReadOnlyList<IReadOnlyList<Position>> outlines, double y)
    {
        List<double> crossings = new List<double>();
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++)
            {
                Position a = outline[i];
                Position b = outline[j];
                if ((a.Y > y) != (b.Y > y))
                {
                    crossings.Add(a.X + (y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                }
            }
        }

        crossings.Sort();
        return crossings;
    }
}
