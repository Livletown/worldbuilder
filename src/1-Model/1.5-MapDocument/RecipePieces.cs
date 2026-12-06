// RecipePieces.cs
//
// WHAT: makes a recipe for a PIECE of a styled border (fix after 0.15.0,
// "the noise stretches when scaling provinces"). When a styled border is
// cut in two by a later line, each piece gets the part of the old guide
// that lies between the piece's ends, with the same style, roughness and
// seed.
//
// WHY: the Scale and rotate tool can only generate a border's style again
// at the new size when the border has a recipe. Before this fix, a recipe
// was kept only for a border that was never cut. In a real map nearly
// every styled border is cut (an island coast cut by the lines that split
// the island into provinces), so most borders had no recipe and were
// simply stretched: their bays and crests grew with the province.
//
// WHAT A PIECE RECIPE MEANS: generating it again does NOT give back the
// exact present line (a style shapes the whole guide at once); it gives a
// new line in the same style along the same route. That is exactly what
// the resize and the Edit shape tool's route mode need. The present line
// is still the one saved and drawn (design decision 8b), so nothing on the
// map changes until such a tool is used.
//
// HOW (plain geometry, no tricks):
// (Steps 1 and 2 are in RecipePieceMatching.cs.)
//   1. the piece's inner positions that are positions of the whole line
//      must appear there, in order, one after the other (a cut never moves
//      the positions it keeps). Its other inner positions are ones that
//      "fit to neighbours" added on the whole line's segments (it adds
//      positions along long segments: OutlineFitter.Densify, subset 1.1);
//   2. every position of the piece, its two ends included, must lie on
//      the whole line, within a tolerance, from start to end (a cut adds
//      a new position on a segment; fitting may pull a position onto a
//      neighbour's border, by at most the fit distance). Bug fixed in
//      0.17.1: before, every inner position had to be one of the whole
//      line's own, so with "Fit to neighbours" on (the default) a resized
//      province lost its recipes after the first resize, and the next
//      resizes only stretched its details;
//   3. each end is projected on the guide (the closest point on it); the
//      piece's guide is: its start, the guide's positions between the two
//      projections, its end. A guide much longer than the piece itself
//      means an end was projected on the wrong part of the guide (a
//      narrow neck of land): no recipe then.
// A piece with fewer than 3 positions (one straight segment) gets none:
// it has no details to stretch.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Recipes for pieces of styled borders (see the file header).</summary>
public static class RecipePieces
{
    /// <summary>
    /// How far, in map units, a cut end may be from the whole line: a cut
    /// puts its new junction on a segment within rounding, or moves it by
    /// at most the fine snap distance (FineSnap.Largest); twice that, to be safe.
    /// </summary>
    public const double EndTolerance = 2 * FineSnap.Largest;

    // A piece's guide may be at most this many times longer than the piece
    // (see the file header, step 3). A styled line is nearly always longer
    // than its guide, so a correct guide is shorter than the piece.
    private const double LongestGuide = 1.5;

    /// <summary>
    /// The recipe of a piece of a styled line, or null when the piece is not
    /// a piece of that line (or is too short to have its own guide).
    /// Example: a coast line of 200 positions cut at its 80th position gives
    /// two pieces, each with the part of the coast's guide on its side.
    /// </summary>
    /// <param name="whole">The recipe of the whole line (its border ID is not used).</param>
    /// <param name="wholeLine">The whole line, from its start to its end (the line made from <paramref name="whole"/>).</param>
    /// <param name="pieceId">The ID of the piece's border, for the new recipe.</param>
    /// <param name="piece">The piece's line, from its start to its end, in the same direction as the whole line.</param>
    /// <returns>The piece's recipe, or null.</returns>
    public static BorderRecipe? PieceOf(BorderRecipe whole, IReadOnlyList<Position> wholeLine, string pieceId,
        IReadOnlyList<Position> piece)
    {
        return PieceOf(whole, wholeLine, pieceId, piece, EndTolerance);
    }

    /// <summary>
    /// As <see cref="PieceOf(BorderRecipe, IReadOnlyList{Position}, string, IReadOnlyList{Position})"/>,
    /// with a chosen tolerance: how far, in map units, a position of the
    /// piece may be from the whole line. Example: after a resize with
    /// "Fit to neighbours", the fit distance (a position pulled onto a
    /// neighbour's border moved by at most that much).
    /// </summary>
    /// <param name="whole">The recipe of the whole line (its border ID is not used).</param>
    /// <param name="wholeLine">The whole line, from its start to its end.</param>
    /// <param name="pieceId">The ID of the piece's border, for the new recipe.</param>
    /// <param name="piece">The piece's line, in the same direction as the whole line.</param>
    /// <param name="tolerance">The tolerance, in map units; values below <see cref="EndTolerance"/> count as EndTolerance.</param>
    /// <returns>The piece's recipe, or null.</returns>
    public static BorderRecipe? PieceOf(BorderRecipe whole, IReadOnlyList<Position> wholeLine, string pieceId,
        IReadOnlyList<Position> piece, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(wholeLine);
        return PieceOf(whole, wholeLine, new HashSet<Position>(wholeLine), pieceId, piece, tolerance);
    }

    // As the public PieceOf, with the set of the whole line's positions
    // made once by the caller (RecipePieceIndex makes it once per line,
    // not once per piece: a big resize checks hundreds of pieces).
    internal static BorderRecipe? PieceOf(BorderRecipe whole, IReadOnlyList<Position> wholeLine, HashSet<Position> wholePositions,
        string pieceId, IReadOnlyList<Position> piece, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(whole);
        ArgumentNullException.ThrowIfNull(wholeLine);
        ArgumentNullException.ThrowIfNull(pieceId);
        ArgumentNullException.ThrowIfNull(piece);
        double usedTolerance = double.IsFinite(tolerance) ? Math.Max(tolerance, EndTolerance) : EndTolerance;
        if (piece.Count < 3 || wholeLine.Count < 2 || whole.Guide.Count < 2
            || !RecipePieceMatching.LiesOnLine(wholeLine, wholePositions, piece, usedTolerance))
        {
            return null;
        }

        List<Position>? guide = GuideBetween(whole.Guide, piece[0], piece[piece.Count - 1]);
        if (guide == null || LengthOf(guide) > LongestGuide * LengthOf(piece))
        {
            return null;
        }

        return new BorderRecipe(pieceId, guide, whole.StyleName, whole.StyleVersion, whole.Roughness, whole.Seed,
            whole.Extras);
    }

    // Step 3 of the file header: the part of the guide between the two
    // ends, starting and ending exactly on them; null when not found.
    private static List<Position>? GuideBetween(IReadOnlyList<Position> wholeGuide, Position start, Position end)
    {
        List<Position> guide = RecipePieceMatching.Twice(wholeGuide);
        bool closed = guide.Count > wholeGuide.Count;
        // A loop's end must be found less than one round after its start.
        double oneRound = LengthOf(wholeGuide);
        double startAt = ClosestAlong(guide, start, -1, closed ? oneRound : double.MaxValue);
        double endAt = ClosestAlong(guide, end, startAt, closed ? startAt + oneRound : double.MaxValue);
        if (startAt < 0 || endAt <= startAt)
        {
            return null;
        }

        List<Position> result = new List<Position> { start };
        double walked = 0;
        for (int i = 0; i < guide.Count - 1; i++)
        {
            double next = walked + SegmentMath.Distance(guide[i], guide[i + 1]);
            // The guide position at the end of segment i, if it lies strictly between the two ends.
            if (next > startAt && next < endAt)
            {
                result.Add(guide[i + 1]);
            }

            walked = next;
        }

        result.Add(end);
        return result;
    }

    // The length of a line, in map units.
    private static double LengthOf(IReadOnlyList<Position> line)
    {
        double length = 0;
        for (int i = 0; i < line.Count - 1; i++)
        {
            length += SegmentMath.Distance(line[i], line[i + 1]);
        }

        return length;
    }

    // How far along the guide (in map units from its start) the point of
    // the guide closest to p is, looking only after "from" and up to
    // "upTo" (included). Ties go to the earliest point, so the result never
    // jumps ahead needlessly. -1 when no part of the guide is in that range.
    private static double ClosestAlong(List<Position> guide, Position p, double from, double upTo)
    {
        double best = double.MaxValue;
        double bestAt = -1;
        double walked = 0;
        for (int i = 0; i < guide.Count - 1; i++)
        {
            Position a = guide[i];
            Position b = guide[i + 1];
            double length = SegmentMath.Distance(a, b);
            // The projection of p on the segment, as a part (0 to 1) of it.
            double t = SegmentMath.ClosestParameter(p, a, b);
            double at = walked + (t * length);
            if (at > from && at <= upTo)
            {
                double distance = SegmentMath.Distance(p, SegmentMath.PointAt(a, b, t));
                if (distance < best)
                {
                    best = distance;
                    bestAt = at;
                }
            }

            walked += length;
        }

        return bestAt;
    }
}
