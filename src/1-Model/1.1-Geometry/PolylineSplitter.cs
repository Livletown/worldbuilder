// PolylineSplitter.cs
//
// WHAT: cuts one line into pieces at given places, each piece running from
// one junction point to the next.
//
// WHY: adding a line means cutting twice: the drawn line is cut wherever it
// meets the network, and every border it crosses is cut at the crossing. Both
// are the same job, so one function does it for both.
//
// How a place on a line is written: "segment number + parameter". A line
// with positions P0, P1, P2 has segments 0 (P0 to P1) and 1 (P1 to P2). Place
// 0 is P0, place 0.5 is halfway to P1, place 1 is P1, place 2 is P2.
//
// Each cut names the junction point the piece ends at. The junction may lie a
// little away from the line (up to the snap distance): the piece then bends
// slightly to reach it. That is what "snapping" means.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>A cut of a line at a place, ending the pieces there at a junction point.</summary>
/// <param name="Place">Segment number plus parameter along that segment (see the file header).</param>
/// <param name="JunctionId">The junction point the pieces meet at.</param>
internal readonly record struct LineCut(double Place, string JunctionId);

/// <summary>One piece of a cut line: from one junction, through some positions, to the next junction.</summary>
/// <param name="StartId">Junction at the piece's start.</param>
/// <param name="EndId">Junction at the piece's end (may equal the start: a loop).</param>
/// <param name="Inner">Positions between the two junctions.</param>
internal sealed record LinePiece(string StartId, string EndId, List<Position> Inner);

/// <summary>Cuts lines into pieces at junction points.</summary>
internal static class PolylineSplitter
{
    // A vertex this close (in place units) to a cut counts as AT the cut, so
    // it is replaced by the junction instead of being kept beside it.
    private const double PlaceTolerance = 1e-9;

    /// <summary>
    /// Cuts a line. The cuts must include the line's start (place 0) and end
    /// (place = number of positions - 1), so every piece has a junction at
    /// both ends.
    /// </summary>
    /// <param name="line">The line's positions, at least 2.</param>
    /// <param name="cuts">Where to cut, in any order.</param>
    /// <param name="graph">Gives the junction positions.</param>
    /// <param name="tinyDistance">Positions closer than this to the previous one are dropped (no zero-length segments).</param>
    /// <returns>The pieces in line order, without empty ones. A piece from a
    /// junction back to itself with only 1 inner position (a spike) IS
    /// returned: see <see cref="IsSpike"/>.</returns>
    public static List<LinePiece> Split(IReadOnlyList<Position> line, List<LineCut> cuts, BorderGraph graph, double tinyDistance)
    {
        List<LineCut> ordered = SortAlongLine(cuts, graph);
        List<LinePiece> pieces = new List<LinePiece>();
        for (int k = 0; k + 1 < ordered.Count; k++)
        {
            LineCut from = ordered[k];
            LineCut to = ordered[k + 1];
            Position startPosition = graph.GetPoint(from.JunctionId).Position;
            Position endPosition = graph.GetPoint(to.JunctionId).Position;

            List<Position> inner = new List<Position>();
            Position previous = startPosition;
            for (int i = 0; i < line.Count; i++)
            {
                bool strictlyBetween = i > from.Place + PlaceTolerance && i < to.Place - PlaceTolerance;
                if (strictlyBetween && SegmentMath.Distance(previous, line[i]) > tinyDistance)
                {
                    inner.Add(line[i]);
                    previous = line[i];
                }
            }

            // The last inner positions must not sit on top of the end junction.
            while (inner.Count > 0 && SegmentMath.Distance(inner[inner.Count - 1], endPosition) <= tinyDistance)
            {
                inner.RemoveAt(inner.Count - 1);
            }

            // A piece from a junction back to itself with no position in
            // between is nothing; with exactly one, it is a "spike" (out to a
            // tip and straight back), which the caller turns into a dead end.
            bool isLoop = from.JunctionId == to.JunctionId;
            if (!isLoop || inner.Count >= 1)
            {
                pieces.Add(new LinePiece(from.JunctionId, to.JunctionId, inner));
            }
        }

        return pieces;
    }

    /// <summary>
    /// True for a piece that goes from a junction out to one position and
    /// straight back (for example a line drawn 0,0 to 10,0 and back to 5,0).
    /// It cannot be a loop (a loop needs 2 inner positions to enclose an
    /// area), so the caller either makes it a dead-end border to its tip, or drops it.
    /// </summary>
    /// <param name="piece">A piece returned by Split.</param>
    /// <returns>True if it is a spike.</returns>
    public static bool IsSpike(LinePiece piece)
    {
        return piece.StartId == piece.EndId && piece.Inner.Count == 1;
    }

    // Sorts the cuts along the line. The same junction often appears several
    // times in a row (a crossing found once from each of two segments): the
    // pieces between such cuts are loops without inner positions, which Split
    // drops. They are NOT merged beforehand, because a closed line has the
    // same junction at its start and its end, with a real loop in between.
    private static List<LineCut> SortAlongLine(List<LineCut> cuts, BorderGraph graph)
    {
        List<LineCut> sorted = new List<LineCut>(cuts);
        sorted.Sort((first, second) =>
        {
            // Two cuts at the same place: order by the junction's position,
            // not its random ID (see GeometricOrder.cs).
            int result = first.Place.CompareTo(second.Place);
            if (result == 0)
            {
                result = GeometricOrder.ComparePositions(graph.GetPoint(first.JunctionId).Position, graph.GetPoint(second.JunctionId).Position);
            }

            return result != 0 ? result : string.CompareOrdinal(first.JunctionId, second.JunctionId);
        });
        return sorted;
    }
}
