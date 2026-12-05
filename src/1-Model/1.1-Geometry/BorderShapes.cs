// BorderShapes.cs
//
// WHAT: compares the shapes of two borders exactly (same ends, same positions).
//
// WHY: a border can be cut and then joined back during one AddLine call
// (BorderJoiner.cs). It is then a new object with the same shape, and must
// not be reported as "changed".

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Exact shape comparisons of borders.</summary>
internal static class BorderShapes
{
    /// <summary>True when both borders have the same end points and the same inner positions.</summary>
    /// <param name="before">One border.</param>
    /// <param name="now">The other border.</param>
    /// <returns>True if their shapes are identical.</returns>
    public static bool HaveSameShape(Border before, Border now)
    {
        return before.StartPointId == now.StartPointId && before.EndPointId == now.EndPointId
            && SamePositions(before.InnerLine, now.InnerLine);
    }

    /// <summary>True when both lists hold exactly the same positions in the same order.</summary>
    /// <param name="first">One list.</param>
    /// <param name="second">The other list.</param>
    /// <returns>True if identical.</returns>
    public static bool SamePositions(IReadOnlyList<Position> first, IReadOnlyList<Position> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }

        return true;
    }
}
