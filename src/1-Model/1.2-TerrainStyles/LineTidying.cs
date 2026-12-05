// LineTidying.cs
//
// WHAT: two finishing touches of the walk styles (step 6c):
//  - RoundCorners: turns corners into curves (rivers), by Chaikin's
//    "corner cutting" (G. Chaikin, "An algorithm for high-speed curve
//    generation", Computer Graphics and Image Processing 3, 1974): each
//    piece is replaced by its points at 1/4 and 3/4; repeated, the corners
//    become smooth bends.
//  - CutLoops: where a line crosses itself in a small loop, keeps the
//    shortcut and drops the loop. The project owner (5 December 2026): "make river twists disappear
//    whenever there is a crossing (it's a shortcut for water, like in real
//    life)", which is how a real meander is cut off into an oxbow lake;
//    and "apply the same rules as river for two fjords meeting".
//
// WHY ANCHORS ARE KEPT: every new position gets an anchor in between its
// neighbours' anchors, so CrossingRepair still works on the result.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Corner rounding and loop cutting for walk lines (see the file header).</summary>
public static class LineTidying
{
    /// <summary>Rounds the corners of a line; both ends stay exactly where they are.</summary>
    /// <param name="line">The line, at least 2 points.</param>
    /// <param name="rounds">How many times to cut the corners (3 gives smooth curves).</param>
    /// <returns>A new, rounder line.</returns>
    public static List<WalkPoint> RoundCorners(List<WalkPoint> line, int rounds)
    {
        ArgumentNullException.ThrowIfNull(line);
        List<WalkPoint> current = line;
        for (int round = 0; round < rounds; round++)
        {
            List<WalkPoint> next = new List<WalkPoint>((current.Count * 2) + 2) { current[0] };
            for (int i = 0; i + 1 < current.Count; i++)
            {
                next.Add(Between(current[i], current[i + 1], 0.25));
                next.Add(Between(current[i], current[i + 1], 0.75));
            }

            next.Add(current[current.Count - 1]);
            current = next;
        }

        return current;
    }

    /// <summary>
    /// Removes small loops: where two pieces cross, the line jumps from the
    /// crossing straight on, but only when the two pieces belong to places
    /// of the guide at most maxAnchorSpan km apart. A bigger loop would cut
    /// off a real part of the user's stroke (a U-shaped bay, for example),
    /// so it is left for the caller to retry or repair.
    /// </summary>
    /// <param name="line">The line.</param>
    /// <param name="maxAnchorSpan">The largest loop to cut, measured along the guide, km.</param>
    /// <returns>A new line without such small loops, same ends.</returns>
    public static List<WalkPoint> CutLoops(List<WalkPoint> line, double maxAnchorSpan)
    {
        ArgumentNullException.ThrowIfNull(line);
        List<WalkPoint> current = new List<WalkPoint>(line);

        // Each cut removes at least one position, so this ends. After a cut
        // at piece i, the search goes on from i: the new pieces are parts of
        // old ones, so they cannot cross any piece before i.
        int start = 0;
        bool cut = true;
        while (cut)
        {
            cut = false;
            for (int i = start; i + 1 < current.Count && !cut; i++)
            {
                for (int j = i + 2; j + 1 < current.Count; j++)
                {
                    if (System.Math.Abs(current[j].Anchor - current[i].Anchor) > maxAnchorSpan)
                    {
                        continue;
                    }

                    WalkPoint? crossing = Crossing(current[i], current[i + 1], current[j], current[j + 1]);
                    if (crossing != null)
                    {
                        // Keep 0..i, the crossing, then j+1..end: positions i+1..j were the loop.
                        List<WalkPoint> shorter = current.GetRange(0, i + 1);
                        shorter.Add(crossing.Value);
                        shorter.AddRange(current.GetRange(j + 1, current.Count - j - 1));
                        current = shorter;
                        start = i;
                        cut = true;
                        break;
                    }
                }
            }
        }

        return current;
    }

    private static WalkPoint Between(WalkPoint a, WalkPoint b, double f)
    {
        return new WalkPoint(a.X + (f * (b.X - a.X)), a.Y + (f * (b.Y - a.Y)), a.Anchor + (f * (b.Anchor - a.Anchor)), a.InFjord && b.InFjord);
    }

    // Where piece a-b crosses piece c-d (strictly inside both), or null.
    private static WalkPoint? Crossing(WalkPoint a, WalkPoint b, WalkPoint c, WalkPoint d)
    {
        // Quick rejection: boxes that do not overlap cannot cross.
        if (Math.Max(c.X, d.X) < Math.Min(a.X, b.X) || Math.Min(c.X, d.X) > Math.Max(a.X, b.X)
            || Math.Max(c.Y, d.Y) < Math.Min(a.Y, b.Y) || Math.Min(c.Y, d.Y) > Math.Max(a.Y, b.Y))
        {
            return null;
        }

        double rx = b.X - a.X;
        double ry = b.Y - a.Y;
        double qx = d.X - c.X;
        double qy = d.Y - c.Y;
        double denominator = (rx * qy) - (ry * qx);
        if (denominator == 0)
        {
            return null;
        }

        double u = (((c.X - a.X) * qy) - ((c.Y - a.Y) * qx)) / denominator;
        double v = (((c.X - a.X) * ry) - ((c.Y - a.Y) * rx)) / denominator;
        if (u <= 0 || u >= 1 || v <= 0 || v >= 1)
        {
            return null;
        }

        return Between(a, b, u);
    }
}
