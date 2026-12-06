// RecipePieceMatching.cs
//
// WHAT: steps 1 and 2 of RecipePieces.cs: does a border's line lie along a
// styled line, so that it is a piece of it? Its own positions must be a
// run of the styled line's positions, and every one of its positions,
// ends included, must lie on the styled line, in order, within a tolerance.
//
// WHY its own file: RecipePieces.cs grew past the 300-line limit with the
// 0.17.1 fix (positions added by "Fit to neighbours" on the styled line's
// segments, and positions pulled onto a neighbour's border, must not stop a
// piece from being found: otherwise a resized province loses its recipes,
// and the next resize only stretches its details).

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Finds whether a line is a piece of a styled line (see the file header).</summary>
internal static class RecipePieceMatching
{
    /// <summary>True when the piece lies along the whole line (steps 1 and 2 of RecipePieces.cs).</summary>
    /// <param name="wholeLine">The whole line, from its start to its end.</param>
    /// <param name="wholePositions">The set of the whole line's positions.</param>
    /// <param name="piece">The piece's line, in the same direction as the whole line.</param>
    /// <param name="tolerance">How far, in map units, a position of the piece may be from the whole line.</param>
    /// <returns>True for a piece of the whole line.</returns>
    public static bool LiesOnLine(IReadOnlyList<Position> wholeLine, HashSet<Position> wholePositions,
        IReadOnlyList<Position> piece, double tolerance)
    {
        // A closed line (a loop: an island drawn in one stroke) can be cut
        // anywhere, so a piece may run over the loop's start. Going round
        // the loop twice lets such a piece be found as one run.
        List<Position> line = Twice(wholeLine);
        List<Position> kept = KeptInnerPositions(wholePositions, piece);
        if (kept.Count == 0)
        {
            return false;
        }

        // A line can pass the same position twice (rare): every place where
        // the run is found is tried, not only the first.
        for (int first = FindRun(line, kept, 1); first >= 0; first = FindRun(line, kept, first + 1))
        {
            int last = first + kept.Count - 1;
            if (last + 1 < line.Count && FollowsLine(line, first - 1, last + 1, piece, tolerance))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A copy of a line; a closed line (first position = last) goes round twice.</summary>
    /// <param name="line">The line.</param>
    /// <returns>A new list.</returns>
    public static List<Position> Twice(IReadOnlyList<Position> line)
    {
        List<Position> result = new List<Position>(line);
        if (line.Count > 2 && line[0] == line[line.Count - 1])
        {
            for (int i = 1; i < line.Count; i++)
            {
                result.Add(line[i]);
            }
        }

        return result;
    }

    // The piece's inner positions (all but its two ends) that are also
    // positions of the whole line, in order. The others were added on the
    // whole line's segments, or pulled onto a neighbour's border.
    private static List<Position> KeptInnerPositions(HashSet<Position> wholePositions, IReadOnlyList<Position> piece)
    {
        List<Position> kept = new List<Position>();
        for (int k = 1; k < piece.Count - 1; k++)
        {
            if (wholePositions.Contains(piece[k]))
            {
                kept.Add(piece[k]);
            }
        }

        return kept;
    }

    // The index in the line, from "from" on, where the positions of "run"
    // start, in the same order one after the other, or -1 when they are
    // not there. Searches start at 1 at the earliest: a run needs a
    // segment before it for the piece's start (on a loop gone round twice,
    // a run at index 0 is also found later, in the second round).
    private static int FindRun(List<Position> line, List<Position> run, int from)
    {
        for (int start = from; start + run.Count <= line.Count; start++)
        {
            bool same = true;
            for (int k = 0; k < run.Count && same; k++)
            {
                same = line[start + k] == run[k];
            }

            if (same)
            {
                return start;
            }
        }

        return -1;
    }

    // True when every position of the piece, in order, lies within the
    // tolerance of the line's segments from index "from" to index "to"
    // (the segment from position i to position i + 1 is "segment i").
    // The piece's start must be on the first of them (just before the
    // run). The walk only goes forward: a position is looked for on the
    // segment of the position before it, then on the following ones.
    private static bool FollowsLine(List<Position> line, int from, int to, IReadOnlyList<Position> piece, double tolerance)
    {
        if (SegmentMath.DistanceToSegment(piece[0], line[from], line[from + 1]) > tolerance)
        {
            return false;
        }

        int segment = from;
        foreach (Position p in piece)
        {
            while (SegmentMath.DistanceToSegment(p, line[segment], line[segment + 1]) > tolerance)
            {
                segment++;
                if (segment >= to)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
