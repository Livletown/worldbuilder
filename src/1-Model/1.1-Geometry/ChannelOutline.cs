// ChannelOutline.cs
//
// WHAT: the outline of a river's water channel (step 7b): a closed line
// that runs along the river at half the channel's width on its left, round
// its far end, and back along its right. The channel is full width in the
// middle and narrows to a point at each end that the caller asks for (the
// ends on land, like the inner end of a fjord). An end that is not
// narrowed stays full width (a fjord's mouth, out at sea).
//
// HOW, step by step:
//   1. The river is simplified with a tolerance of half the width: bends
//      narrower than the channel itself would make its two banks cross.
//   2. Positions are added along it, at most "Step" apart, so the narrowing
//      ends have enough positions to look smooth.
//   3. At each position, the direction across the river ("normal")
//      is the average of the normals of the two pieces meeting there. The
//      banks are moved out along it by half the width there; at a sharp
//      bend that distance is made longer (a "miter", as in drawing
//      programs), so the bank stays at the full distance from both pieces,
//      but never more than twice (otherwise a very sharp bend makes a spike).
//   4. Outline = the left bank, then the right bank backwards, closed.
//      At a narrowed end both banks meet in one position.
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
    // How far, in channel widths, each end narrows (at most a third of the
    // river's length, so a short river still has a full-width middle).
    private const double NarrowingWidths = 2.0;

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

        // Steps 1 and 2.
        List<Position> simple = LineSimplifier.Simplify(line, width / 2);
        double length = LengthOf(simple);
        if (length <= 0)
        {
            return new List<Position>();
        }

        List<Position> river = AddPositions(simple, Math.Max(width / 2, length / 400));

        // Step 3: the distance along the river to each position.
        List<double> along = new List<double> { 0 };
        for (int i = 1; i < river.Count; i++)
        {
            along.Add(along[i - 1] + SegmentMath.Distance(river[i - 1], river[i]));
        }

        double narrowing = Math.Min(NarrowingWidths * width, length / 3);
        List<Position> left = new List<Position>();
        List<Position> right = new List<Position>();
        for (int i = 0; i < river.Count; i++)
        {
            double fromStart = narrowStart ? along[i] : double.PositiveInfinity;
            double fromEnd = narrowEnd ? length - along[i] : double.PositiveInfinity;
            double halfWidth = width / 2 * Math.Min(1, Math.Min(fromStart, fromEnd) / narrowing);
            Position across = OutwardAt(river, i);
            left.Add(new Position(river[i].X + across.X * halfWidth, river[i].Y + across.Y * halfWidth));
            right.Add(new Position(river[i].X - across.X * halfWidth, river[i].Y - across.Y * halfWidth));
        }

        // Step 4. At a narrowed end, the two banks meet in the same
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

    // Adds positions so that no piece is longer than "step".
    private static List<Position> AddPositions(List<Position> line, double step)
    {
        List<Position> result = new List<Position> { line[0] };
        for (int i = 1; i < line.Count; i++)
        {
            double pieceLength = SegmentMath.Distance(line[i - 1], line[i]);
            int parts = Math.Max(1, (int)Math.Ceiling(pieceLength / step));
            for (int k = 1; k <= parts; k++)
            {
                result.Add(SegmentMath.PointAt(line[i - 1], line[i], (double)k / parts));
            }
        }

        return result;
    }

    // The direction to the LEFT bank at position i (of length 1, made longer
    // at a bend, see step 3 of the file header).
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
