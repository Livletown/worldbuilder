// CrossingRepair.cs
//
// WHAT: removes self-crossings from a generated line by pulling the
// positions around each crossing back toward the guide, a little at a
// time, until the line is clean.
//
// WHY: noise and fjords can make a line loop over itself, especially when
// the guide has tight bends. Pulling back only the crossing part keeps the
// rest of the style intact. If 12 rounds are not enough, the caller
// (TerrainStyle.Generate) tries again with a calmer line.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Self-crossing repair for shaped lines (see the file header).</summary>
public static class CrossingRepair
{
    private const int MaximumRounds = 12;

    // How many positions on each side of a crossing segment are pulled back
    // in the first round; each round reaches 2 further, so stubborn knots
    // (tight hairpins in the guide) are smoothed over a wider stretch.
    private const int FirstReach = 4;

    // Each round keeps this part of a position's distance from its anchor.
    private const double Keep = 0.6;

    /// <summary>Returns the line with its self-crossings removed.</summary>
    /// <param name="shaped">The shaped line and its anchors. Its positions are changed.</param>
    /// <param name="frame">The guide the anchors refer to.</param>
    /// <returns>A line that does not cross itself, same ends; null if 12 rounds were not enough.</returns>
    public static List<Position>? Repair(ShapedLine shaped, GuideFrame frame)
    {
        ArgumentNullException.ThrowIfNull(shaped);
        ArgumentNullException.ThrowIfNull(frame);
        List<Position> points = shaped.Points;
        for (int round = 0; round < MaximumRounds; round++)
        {
            List<int> bad = CrossingFinder.FindSelfCrossings(points);
            if (bad.Count == 0)
            {
                return RemoveRepeats(points);
            }

            // Mark every position near a crossing segment, then pull each once.
            bool[] pull = new bool[points.Count];
            foreach (int segment in bad)
            {
                int reach = FirstReach + (2 * round);
                int from = Math.Max(1, segment - reach);
                int to = Math.Min(points.Count - 2, segment + 1 + reach);
                for (int k = from; k <= to; k++)
                {
                    pull[k] = true;
                }
            }

            for (int k = 1; k < points.Count - 1; k++)
            {
                if (pull[k])
                {
                    Position anchor = frame.Map(shaped.Anchors[k], 0);
                    points[k] = SegmentMath.PointAt(anchor, points[k], Keep);
                }
            }
        }

        return null;  // still crossing after all rounds
    }

    // Drops a position equal to the one before it (a zero-length segment).
    private static List<Position> RemoveRepeats(List<Position> points)
    {
        List<Position> result = new List<Position> { points[0] };
        for (int k = 1; k < points.Count - 1; k++)
        {
            if (points[k] != result[result.Count - 1])
            {
                result.Add(points[k]);
            }
        }

        // The last position is the junction and must stay: if the one
        // before it is the same place, that one goes instead.
        Position end = points[points.Count - 1];
        if (result.Count > 1 && result[result.Count - 1] == end)
        {
            result.RemoveAt(result.Count - 1);
        }

        result.Add(end);
        return result;
    }
}
