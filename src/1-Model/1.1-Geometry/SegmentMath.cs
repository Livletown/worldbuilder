// SegmentMath.cs
//
// WHAT: the small pieces of school geometry that the border graph needs:
// the distance between two positions, the point of a segment closest to a
// position, and where two segments cross.
//
// WHY: every border operation (snapping, finding crossings, splitting) is
// built from these few calculations. Keeping them in one place, each with its
// own tests, makes the bigger algorithms easier to read and to trust.
//
// WHY ONLY + - * / AND SQUARE ROOT: CLAUDE.md rule 7. These operations give
// bit-for-bit identical results on every computer (the IEEE 754 standard
// requires them to be correctly rounded), so Windows and macOS always build
// the same map from the same drawing. Functions such as sine or arctangent
// are not guaranteed to be identical everywhere, so they are not used here.
//
// Vocabulary used below:
// - A SEGMENT is a straight piece of line between two positions A and B.
// - A segment's PARAMETER t says where a position lies along it: t = 0 is A,
//   t = 1 is B, t = 0.5 is the middle. The position at t is A + t * (B - A).
// - The CROSS PRODUCT of two directions (x1, y1) and (x2, y2) is
//   x1 * y2 - y1 * x2. It is 0 when the two directions are parallel, and its
//   sign says whether the second turns left or right from the first.
//   Source: any analytic geometry text; the crossing formula is the classic
//   one described by R. Sedgewick, "Algorithms" (chapter on geometric
//   algorithms), and by Paul Bourke, "Intersection point of two line
//   segments in 2 dimensions" (1989).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Where two segments cross (see <see cref="SegmentMath.TryCrossing"/>).</summary>
/// <param name="Where">The crossing position.</param>
/// <param name="TOnFirst">Parameter of the crossing along the first segment (0 to 1).</param>
/// <param name="TOnSecond">Parameter of the crossing along the second segment (0 to 1).</param>
public readonly record struct SegmentCrossing(Position Where, double TOnFirst, double TOnSecond);

/// <summary>Plain-arithmetic geometry on positions and segments.</summary>
public static class SegmentMath
{
    /// <summary>The straight-line distance between two positions.</summary>
    /// <param name="a">First position.</param>
    /// <param name="b">Second position.</param>
    /// <returns>The distance, never negative. Example: (0,0) to (3,4) gives 5.</returns>
    public static double Distance(Position a, Position b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>The position at parameter t along the segment from a to b.</summary>
    /// <param name="a">Start of the segment (t = 0).</param>
    /// <param name="b">End of the segment (t = 1).</param>
    /// <param name="t">Where along the segment. Example: 0.5 gives the middle.</param>
    /// <returns>The position a + t * (b - a).</returns>
    public static Position PointAt(Position a, Position b, double t)
    {
        // Exact ends: avoids a tiny rounding difference at t = 0 or t = 1.
        if (t == 0)
        {
            return a;
        }

        if (t == 1)
        {
            return b;
        }

        return new Position(a.X + t * (b.X - a.X), a.Y + t * (b.Y - a.Y));
    }

    /// <summary>
    /// Finds the parameter of the point of segment a-b closest to position p.
    /// </summary>
    /// <param name="p">The position to look from.</param>
    /// <param name="a">Start of the segment.</param>
    /// <param name="b">End of the segment.</param>
    /// <returns>
    /// A parameter between 0 and 1. Example: p = (5, 3), a = (0, 0), b = (10, 0)
    /// gives 0.5, because the closest point is (5, 0). If a and b are the same
    /// position, the answer is 0.
    /// </returns>
    public static double ClosestParameter(Position p, Position a, Position b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double lengthSquared = dx * dx + dy * dy;
        if (lengthSquared == 0)
        {
            return 0;
        }

        // Projection of (p - a) onto the segment's direction, divided by the
        // squared length: the standard "project a point onto a line" formula.
        double t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared;

        // Clamp: a projection beyond an end means that end is the closest point.
        if (t < 0)
        {
            return 0;
        }

        if (t > 1)
        {
            return 1;
        }

        return t;
    }

    /// <summary>The distance from position p to the closest point of segment a-b.</summary>
    /// <param name="p">The position to look from.</param>
    /// <param name="a">Start of the segment.</param>
    /// <param name="b">End of the segment.</param>
    /// <returns>The distance. Example: (5, 3) to the segment (0,0)-(10,0) gives 3.</returns>
    public static double DistanceToSegment(Position p, Position a, Position b)
    {
        double t = ClosestParameter(p, a, b);
        return Distance(p, PointAt(a, b, t));
    }

    /// <summary>The distance from position p to the closest point of a line made of several segments (step 7b).</summary>
    /// <param name="p">The position to look from.</param>
    /// <param name="line">The line, at least 1 position.</param>
    /// <returns>The distance. Example: (5, 3) to the line (0,0)-(10,0)-(10,10) gives 3.</returns>
    public static double DistanceToLine(Position p, IReadOnlyList<Position> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        double best = Distance(p, line[0]);
        for (int i = 1; i < line.Count; i++)
        {
            best = Math.Min(best, DistanceToSegment(p, line[i - 1], line[i]));
        }

        return best;
    }

    /// <summary>
    /// Finds where segment a-b and segment c-d cross, if they do.
    /// </summary>
    /// <param name="a">Start of the first segment.</param>
    /// <param name="b">End of the first segment.</param>
    /// <param name="c">Start of the second segment.</param>
    /// <param name="d">End of the second segment.</param>
    /// <param name="crossing">The crossing, when the answer is true.</param>
    /// <returns>
    /// True when the two segments meet at exactly one position, ends included.
    /// False when they do not meet, or when they are parallel (also when they
    /// lie on the same line: such overlaps are found by the snapping checks of
    /// the border graph instead, which look at each end separately).
    /// Example: (0,0)-(10,10) and (0,10)-(10,0) cross at (5,5), t = 0.5 on both.
    /// </returns>
    public static bool TryCrossing(Position a, Position b, Position c, Position d, out SegmentCrossing crossing)
    {
        crossing = default;

        // Directions of the two segments.
        double rx = b.X - a.X;
        double ry = b.Y - a.Y;
        double sx = d.X - c.X;
        double sy = d.Y - c.Y;

        double denominator = rx * sy - ry * sx;  // cross(r, s)

        // Parallel (or nearly): no single crossing position. "Nearly" is
        // measured relative to the segment lengths, so it works the same for
        // a map 100 units wide and one 100,000 units wide.
        double scale = Math.Sqrt((rx * rx + ry * ry) * (sx * sx + sy * sy));
        if (scale == 0 || Math.Abs(denominator) <= scale * 1e-12)
        {
            return false;
        }

        // Solve a + t * r = c + u * s for t and u (Cramer's rule).
        double acx = c.X - a.X;
        double acy = c.Y - a.Y;
        double t = (acx * sy - acy * sx) / denominator;  // cross(c - a, s) / cross(r, s)
        double u = (acx * ry - acy * rx) / denominator;  // cross(c - a, r) / cross(r, s)

        if (t < 0 || t > 1 || u < 0 || u > 1)
        {
            return false;
        }

        crossing = new SegmentCrossing(PointAt(a, b, t), t, u);
        return true;
    }
}
