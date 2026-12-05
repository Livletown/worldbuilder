// DuplicateFinder.cs
//
// WHAT: tells whether a piece of a newly drawn line is a "double" of a border
// that already exists: same two junctions, and the same course everywhere
// (closer than the snap distance).
//
// WHY: when the user traces over an existing border, for example to start a
// new border from the coast, the traced stretch must not become a second
// border on top of the first. Two borders on top of each other would enclose
// a province with no area, which breaks province detection (step 2b).
//
// The test: every vertex of each line lies within the snap distance of the
// other line. Checking both directions matters: a short straight piece is
// near a long winding border at its two ends, but the winding border's
// middle is far from the straight piece. (This is a discrete form of the
// "Hausdorff distance" between two shapes.)

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Finds new pieces that double an existing border.</summary>
internal static class DuplicateFinder
{
    /// <summary>True when an existing border joins the same two junctions along the same course.</summary>
    /// <param name="graph">The graph, already holding the cut-up existing borders.</param>
    /// <param name="piece">The new piece.</param>
    /// <param name="snapDistance">How close counts as "the same course".</param>
    /// <returns>True if the piece should not be added.</returns>
    public static bool DuplicatesExistingBorder(BorderGraph graph, LinePiece piece, double snapDistance)
    {
        List<Position> pieceLine = new List<Position>();
        pieceLine.Add(graph.GetPoint(piece.StartId).Position);
        pieceLine.AddRange(piece.Inner);
        pieceLine.Add(graph.GetPoint(piece.EndId).Position);

        foreach (string borderId in graph.BorderIdsAt(piece.StartId))
        {
            Border border = graph.GetBorder(borderId);
            bool sameEnds = (border.StartPointId == piece.StartId && border.EndPointId == piece.EndId)
                || (border.StartPointId == piece.EndId && border.EndPointId == piece.StartId);
            if (!sameEnds)
            {
                continue;
            }

            List<Position> borderLine = graph.FullLine(border);
            if (AllNear(pieceLine, borderLine, snapDistance) && AllNear(borderLine, pieceLine, snapDistance))
            {
                return true;
            }
        }

        return false;
    }

    // True when every position of "vertices" is within the distance of the line.
    private static bool AllNear(List<Position> vertices, List<Position> line, double distance)
    {
        foreach (Position vertex in vertices)
        {
            if (DistanceToLine(vertex, line) > distance)
            {
                return false;
            }
        }

        return true;
    }

    private static double DistanceToLine(Position p, List<Position> line)
    {
        double best = double.MaxValue;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            double distance = SegmentMath.DistanceToSegment(p, line[i], line[i + 1]);
            if (distance < best)
            {
                best = distance;
            }
        }

        return best;
    }
}
