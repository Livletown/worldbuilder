// PieceRanking.cs
//
// WHAT: when a line cuts a province into pieces, decides which piece keeps
// the province's ID and name (the first after sorting); the others get new IDs.
//
// WHY THESE RULES, in order:
//   1. A piece lying inside another piece, as an island, comes after it.
//      Drawing a closed loop inside a province creates a new province INSIDE
//      it; the surrounding province should stay itself even when the loop is
//      large (the independent review of step 2b found that "largest first"
//      alone gave the ID to a big drawn island).
//   2. Then the larger piece first: cutting a corner off a province leaves
//      the province with a corner missing, not a new province.
//      Areas within one part in a billion of each other count as equal:
//      the same area summed from a different starting border can differ in
//      its last digit, and starting borders depend on the random IDs.
//   3. Then by position: the piece whose top-left-most corner comes first
//      (GeometricOrder.cs). Never by random IDs, so the same drawing always
//      gives the same result.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Orders the pieces of a cut province (see the file header).</summary>
internal static class PieceRanking
{
    // Relative tolerance of rule 2.
    private const double SameAreaTolerance = 1e-9;

    /// <summary>Sorts the pieces: the first one keeps the province's ID.</summary>
    /// <param name="graph">The graph the pieces were found in.</param>
    /// <param name="pieces">The pieces, sorted in place.</param>
    public static void Sort(BorderGraph graph, List<Face> pieces)
    {
        HashSet<Face> islands = FindIslands(pieces);
        pieces.Sort((first, second) => Compare(graph, islands, first, second));
    }

    // Rule 1: a piece is an island of another piece when its outer walk
    // belongs to the same connected group of borders as one of the other
    // piece's holes (the island's coast seen from both sides).
    private static HashSet<Face> FindIslands(List<Face> pieces)
    {
        HashSet<Face> islands = new HashSet<Face>();
        foreach (Face piece in pieces)
        {
            foreach (Face other in pieces)
            {
                if (other == piece)
                {
                    continue;
                }

                foreach (FaceCycle hole in other.Holes)
                {
                    if (hole.Group == piece.Outer.Group)
                    {
                        islands.Add(piece);
                    }
                }
            }
        }

        return islands;
    }

    private static int Compare(BorderGraph graph, HashSet<Face> islands, Face first, Face second)
    {
        int byIsland = islands.Contains(first).CompareTo(islands.Contains(second));
        if (byIsland != 0)
        {
            return byIsland;  // false (not an island) comes first
        }

        double a = first.TwiceArea;
        double b = second.TwiceArea;
        if (Math.Abs(a - b) > SameAreaTolerance * Math.Max(Math.Abs(a), Math.Abs(b)))
        {
            return b.CompareTo(a);  // larger first
        }

        return GeometricOrder.ComparePositions(FirstCorner(graph, first), FirstCorner(graph, second));
    }

    // The corner of the outer walk that comes first by position, whatever
    // border the walk happens to start with.
    private static Position FirstCorner(BorderGraph graph, Face face)
    {
        List<Position> outline = face.Outer.Outline(graph);
        Position best = outline[0];
        foreach (Position corner in outline)
        {
            if (GeometricOrder.ComparePositions(corner, best) < 0)
            {
                best = corner;
            }
        }

        return best;
    }
}
