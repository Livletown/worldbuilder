// GeometricOrder.cs
//
// WHAT: compares positions and borders by WHERE they are (left to right,
// then top to bottom), never by their IDs.
//
// WHY: IDs are random (StableIds.cs). When the line-adding algorithm has to
// choose between two equal options, for example two junctions at exactly the
// same distance, choosing by ID would make the result depend on chance, and
// the same drawing could give two different networks. Choosing by position
// gives the same answer every time, on every computer. The ID is used only
// as the very last tie-break, between things that lie at the same place.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Orders positions and borders by geometry.</summary>
internal static class GeometricOrder
{
    /// <summary>Compares two positions: smaller X first, then smaller Y.</summary>
    /// <param name="first">One position.</param>
    /// <param name="second">The other.</param>
    /// <returns>Negative if first comes first, 0 if equal, positive otherwise.</returns>
    public static int ComparePositions(Position first, Position second)
    {
        int result = first.X.CompareTo(second.X);
        return result != 0 ? result : first.Y.CompareTo(second.Y);
    }

    /// <summary>Compares two borders by their whole line, position by position; the ID only breaks a perfect tie.</summary>
    /// <param name="graph">The graph holding both borders.</param>
    /// <param name="firstId">One border's ID.</param>
    /// <param name="secondId">The other border's ID.</param>
    /// <returns>Negative if first comes first, 0 if the same border.</returns>
    public static int CompareBorders(BorderGraph graph, string firstId, string secondId)
    {
        List<Position> first = graph.FullLine(graph.GetBorder(firstId));
        List<Position> second = graph.FullLine(graph.GetBorder(secondId));
        for (int i = 0; i < first.Count && i < second.Count; i++)
        {
            int result = ComparePositions(first[i], second[i]);
            if (result != 0)
            {
                return result;
            }
        }

        int byLength = first.Count.CompareTo(second.Count);
        return byLength != 0 ? byLength : string.CompareOrdinal(firstId, secondId);
    }

    /// <summary>Sorts border IDs with <see cref="CompareBorders"/>.</summary>
    /// <param name="graph">The graph holding the borders.</param>
    /// <param name="borderIds">The IDs, sorted in place.</param>
    public static void SortBorders(BorderGraph graph, List<string> borderIds)
    {
        borderIds.Sort((first, second) => CompareBorders(graph, first, second));
    }
}
