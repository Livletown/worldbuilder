// StyleRoutes.cs
//
// WHAT: makes a route (the rough guide a style follows) from a border's
// present line, and checks whether an old route still fits a line
// (0.17.2). The route is the line simplified (Douglas-Peucker,
// LineSimplifier in 1.1) with a tolerance as large as the style's own big
// wiggles at the given roughness: the old details are smoothed away, the
// general shape stays.
//
// WHY: a border must never lose its style (the project owner's rule), even
// when its line no longer follows its old route (a junction moved far, a
// styled border joined with a plain one) or when it never had one
// (RestyleBordersCommand). One shared rule, used by those places.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Routes made from present lines (see the file header).</summary>
public static class StyleRoutes
{
    /// <summary>
    /// How far, in map units, a route may be from the line it is made of:
    /// the style's big wiggles at this roughness (a walk style's big layer
    /// distance x 2 x roughness), or a hundredth of the line's length for
    /// another style, whichever is larger; never below <paramref name="smallest"/>.
    /// </summary>
    /// <param name="style">The style, or null when unknown here.</param>
    /// <param name="roughness">The roughness, from 0 to 1.</param>
    /// <param name="line">The present line.</param>
    /// <param name="smallest">The smallest tolerance, above 0 (the fine snap distance).</param>
    /// <returns>The tolerance.</returns>
    public static double Tolerance(TerrainStyle? style, double roughness, IReadOnlyList<Position> line, double smallest)
    {
        ArgumentNullException.ThrowIfNull(line);
        double wiggle = style is WalkStyle walk ? walk.Settings.Big.MaxDistance * 2 * roughness : 0;
        return Math.Max(Math.Max(wiggle, LengthOf(line) / 100), smallest);
    }

    /// <summary>A route made from a line: the line simplified within the tolerance (ends kept).</summary>
    /// <param name="line">The line, at least 2 positions.</param>
    /// <param name="tolerance">From <see cref="Tolerance"/>.</param>
    /// <returns>A new list.</returns>
    public static List<Position> FromLine(IReadOnlyList<Position> line, double tolerance)
    {
        return LineSimplifier.Simplify(line, tolerance);
    }

    /// <summary>
    /// True when every position of the line lies within three times the
    /// tolerance of the route (a style's line strays up to about twice its
    /// big wiggles, fjords further: measured on the built-in styles).
    /// </summary>
    /// <param name="route">The route, at least 2 positions.</param>
    /// <param name="line">The line.</param>
    /// <param name="tolerance">From <see cref="Tolerance"/>.</param>
    /// <returns>True when the route still describes the line.</returns>
    public static bool Fits(IReadOnlyList<Position> route, IReadOnlyList<Position> line, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(line);
        foreach (Position p in line)
        {
            double closest = double.MaxValue;
            for (int i = 0; i < route.Count - 1 && closest > 3 * tolerance; i++)
            {
                closest = Math.Min(closest, SegmentMath.DistanceToSegment(p, route[i], route[i + 1]));
            }

            if (closest > 3 * tolerance)
            {
                return false;
            }
        }

        return true;
    }

    private static double LengthOf(IReadOnlyList<Position> line)
    {
        double length = 0;
        for (int i = 0; i < line.Count - 1; i++)
        {
            length += SegmentMath.Distance(line[i], line[i + 1]);
        }

        return length;
    }
}
