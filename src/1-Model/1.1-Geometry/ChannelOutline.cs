// ChannelOutline.cs
//
// WHAT: the outline of a river's water channel: a closed line that runs
// along the river on its left, round its far end, and back along its right.
// Since step 10b the channel is shaped like a fjord of the "Fjords" border
// style: a few STRAIGHT pieces with sharp bends, widest at its mouth (an end
// out at sea) and narrowing steadily to a sharp tip at each end on land.
//
// WHY: the project owner tested the 0.7.0 channel (a smooth band of even
// width that only narrowed near its ends) and found it was "not really what
// he had in mind"; he chose, on a decision card (5 December 2026), "the
// river becomes the centre of a fjord: a few straight bent pieces,
// tapering, sharp tip, no small bumps". Fjords (FjordChannel.cs in 1.2) are
// built the same way: straight pieces, a width that shrinks towards the tip.
//
// HOW, step by step:
//   1. The river is simplified with a tolerance of half the channel's
//      width (the river then stays inside the channel at its mouth; near
//      a land tip, where the channel is narrow, the river's own small
//      wiggles may show beside the water: a known limit): its
//      small wiggles disappear and only a few straight pieces remain, which
//      still follow the river's big bends ("angular").
//   2. Where both ends are on land, a corner is added half way along, so the
//      channel is widest in its middle.
//   3. The half-width at each corner: the channel's full width at a sea end
//      (or everywhere, when no end is on land, as for a strait), shrinking
//      to 0 at a land end, as (distance from that end / distance to the
//      widest place) to the power 0.75: like a fjord's sides, which
//      narrow slowly at first and quickly near the tip.
//   4. At each corner, the banks are moved out along the average of the
//      two pieces' normals; at a sharp bend that distance is made longer (a
//      "miter", as in drawing programs), but never more than twice. Between
//      corners the banks are straight.
//   5. Outline = the left bank, then the right bank backwards, closed.
//      At a narrowed end both banks meet in one position (the tip).
//
// WHY HERE (1.1): it is plain geometry with plain arithmetic (CLAUDE.md,
// rule 7), so Windows and macOS give the same outline. Whether the outline
// crosses itself is checked by the caller (subset 1.5), which can then
// refuse with a helpful message.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Makes the outline of a water channel along a line (see the file header).</summary>
public static class ChannelOutline
{
    // The bank is never moved out more than this many half-widths at a bend.
    private const double MaximumMiter = 2.0;

    /// <summary>Makes the outline.</summary>
    /// <param name="line">The river's line, at least 2 positions, not closed.</param>
    /// <param name="width">The channel's full width in map units, above 0.</param>
    /// <param name="narrowStart">True to narrow the channel to a point at the line's start.</param>
    /// <param name="narrowEnd">True to narrow it to a point at the line's end.</param>
    /// <returns>A closed outline (the last position repeats the first), or an empty list when the line has no length.</returns>
    /// <exception cref="ArgumentException">Fewer than 2 positions, or a width that is not above 0.</exception>
    public static List<Position> Make(IReadOnlyList<Position> line, double width, bool narrowStart, bool narrowEnd)
    {
        ArgumentNullException.ThrowIfNull(line);
        if (line.Count < 2)
        {
            throw new ArgumentException("A channel needs a line of at least 2 positions.", nameof(line));
        }

        if (!(width > 0) || double.IsInfinity(width))
        {
            throw new ArgumentException("The channel width must be a number above 0.", nameof(width));
        }

        // Step 1.
        List<Position> river = LineSimplifier.Simplify(line, width / 2);
        double length = LengthOf(river);
        if (length <= 0)
        {
            return new List<Position>();
        }

        // Step 2.
        if (narrowStart && narrowEnd)
        {
            river = WithCornerHalfWay(river, length);
        }

        // Step 3: the distance along the river to each corner, then its half-width.
        List<double> along = new List<double> { 0 };
        for (int i = 1; i < river.Count; i++)
        {
            along.Add(along[i - 1] + SegmentMath.Distance(river[i - 1], river[i]));
        }

        // Step 4.
        List<Position> left = new List<Position>();
        List<Position> right = new List<Position>();
        for (int i = 0; i < river.Count; i++)
        {
            double halfWidth = width / 2 * Taper(along[i], length, narrowStart, narrowEnd);
            Position across = OutwardAt(river, i);
            left.Add(new Position(river[i].X + across.X * halfWidth, river[i].Y + across.Y * halfWidth));
            right.Add(new Position(river[i].X - across.X * halfWidth, river[i].Y - across.Y * halfWidth));
        }

        // Step 5. At a narrowed end, the two banks meet in the same
        // position: it is kept once.
        List<Position> outline = new List<Position>();
        foreach (Position position in left)
        {
            AddIfNew(outline, position);
        }

        for (int i = right.Count - 1; i >= 0; i--)
        {
            AddIfNew(outline, right[i]);
        }

        if (outline[outline.Count - 1] != outline[0])
        {
            outline.Add(outline[0]);
        }

        return outline;
    }

    private static void AddIfNew(List<Position> outline, Position position)
    {
        if (outline.Count == 0 || outline[outline.Count - 1] != position)
        {
            outline.Add(position);
        }
    }

    /// <summary>The length of a line (the sum of its pieces).</summary>
    /// <param name="line">The line.</param>
    /// <returns>Its length in map units.</returns>
    public static double LengthOf(IReadOnlyList<Position> line)
    {
        ArgumentNullException.ThrowIfNull(line);
        double length = 0;
        for (int i = 1; i < line.Count; i++)
        {
            length += SegmentMath.Distance(line[i - 1], line[i]);
        }

        return length;
    }

    /// <summary>
    /// The share of the full width at a distance along the channel (step 3
    /// of the file header): 1 at a sea end, 0 at a land end.
    /// Example: one land end, half way along: 0.5 ^ 0.75 = 0.59.
    /// </summary>
    /// <param name="along">Distance from the start, in map units.</param>
    /// <param name="length">The channel's whole length, above 0.</param>
    /// <param name="narrowStart">True when the start is on land.</param>
    /// <param name="narrowEnd">True when the end is on land.</param>
    /// <returns>A share from 0 to 1.</returns>
    public static double Taper(double along, double length, bool narrowStart, bool narrowEnd)
    {
        double share;
        if (narrowStart && narrowEnd)
        {
            share = Math.Min(along, length - along) / (length / 2);
        }
        else if (narrowStart)
        {
            share = along / length;
        }
        else if (narrowEnd)
        {
            share = (length - along) / length;
        }
        else
        {
            return 1;
        }

        share = Math.Clamp(share, 0, 1);
        // share ^ 0.75, written with square roots only: Math.Pow may differ
        // in its last digits between computers, square roots never do.
        double root = Math.Sqrt(share);
        return root * Math.Sqrt(root);
    }

    // The line with one more corner at half its length (unless a corner is already there).
    private static List<Position> WithCornerHalfWay(List<Position> line, double length)
    {
        double half = length / 2;
        double walked = 0;
        List<Position> result = new List<Position> { line[0] };
        bool added = false;
        for (int i = 1; i < line.Count; i++)
        {
            double piece = SegmentMath.Distance(line[i - 1], line[i]);
            if (!added && walked < half && walked + piece > half && piece > 0)
            {
                result.Add(SegmentMath.PointAt(line[i - 1], line[i], (half - walked) / piece));
                added = true;
            }

            walked += piece;
            result.Add(line[i]);
        }

        return result;
    }

    // The direction to the LEFT bank at position i (of length 1, made longer
    // at a bend, see step 4 of the file header).
    private static Position OutwardAt(List<Position> river, int i)
    {
        // At the first and last positions, there is only one piece.
        if (i == 0)
        {
            return NormalOf(river[0], river[1]);
        }

        if (i == river.Count - 1)
        {
            return NormalOf(river[i - 1], river[i]);
        }

        Position before = NormalOf(river[i - 1], river[i]);
        Position after = NormalOf(river[i], river[i + 1]);
        double x = before.X + after.X;
        double y = before.Y + after.Y;
        double size = Math.Sqrt(x * x + y * y);
        if (size < 1e-9)
        {
            // The river turns right back on itself: use the piece before.
            return before;
        }

        x /= size;
        y /= size;
        // How much the averaged normal leans away from the pieces' own normals.
        double lean = x * before.X + y * before.Y;
        double miter = Math.Min(MaximumMiter, 1 / Math.Max(lean, 1 / MaximumMiter));
        return new Position(x * miter, y * miter);
    }

    // The normal (at a right angle, of length 1) of a piece, pointing to its left.
    private static Position NormalOf(Position from, Position to)
    {
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double size = Math.Sqrt(dx * dx + dy * dy);
        if (size < 1e-12)
        {
            return new Position(0, 0);
        }

        return new Position(-dy / size, dx / size);
    }
}
