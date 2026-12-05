// ShapeLine.cs
//
// WHAT: the small types the Edit shape tool (step 10e) works with: a node
// (ShapeNode), a line with its nodes (ShapeLine), and what a line shows
// (ShapeLineKind). ShapeNodes.cs finds them on the map.
//
// WHY A SEPARATE FILE: ShapeNodes.cs stays under the 300-line limit once
// rivers and lone lines were added (after 0.15.0).

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>What a line of the Edit shape tool shows.</summary>
public enum ShapeLineKind
{
    /// <summary>The border's exact line (every position of its final line).</summary>
    Exact,

    /// <summary>The border's route: the rough guide its style generated it from.</summary>
    Route,
}

/// <summary>
/// One node: a junction (PointId set, the others null and -1) or an inner
/// node of a line (BorderId and Index set, Index from 1 to the line's
/// length minus 2). Example: <c>new ShapeNode(null, "b-7", 3)</c>.
/// </summary>
/// <param name="PointId">The junction point's ID, or null for an inner node.</param>
/// <param name="BorderId">The border's ID, or null for a junction.</param>
/// <param name="Index">The position's index in the line (start = 0), or -1 for a junction.</param>
public readonly record struct ShapeNode(string? PointId, string? BorderId, int Index)
{
    /// <summary>True for a junction node.</summary>
    public bool IsJunction
    {
        get { return PointId != null; }
    }
}

/// <summary>One border (or river) as the Edit shape tool shows it.</summary>
public sealed class ShapeLine
{
    /// <summary>Creates a line.</summary>
    /// <param name="borderId">The border, or the river.</param>
    /// <param name="kind">Exact line or route.</param>
    /// <param name="startPointId">The junction at its start, or null for a river.</param>
    /// <param name="endPointId">The junction at its end (the same for a loop), or null for a river.</param>
    /// <param name="positions">Every position from start to end. Copied.</param>
    public ShapeLine(string borderId, ShapeLineKind kind, string? startPointId, string? endPointId, IEnumerable<Position> positions)
    {
        BorderId = borderId;
        Kind = kind;
        StartPointId = startPointId;
        EndPointId = endPointId;
        Positions = new List<Position>(positions);
    }

    /// <summary>The border's ID (or the river's ID: see <see cref="IsRiver"/>).</summary>
    public string BorderId { get; }

    /// <summary>True for a river: its ends are ordinary nodes, not junctions.</summary>
    public bool IsRiver
    {
        get { return StartPointId == null; }
    }

    /// <summary>The first index of a node that belongs to this line alone (0 for a river, else 1).</summary>
    public int FirstOwnIndex
    {
        get { return IsRiver ? 0 : 1; }
    }

    /// <summary>The last index of a node that belongs to this line alone.</summary>
    public int LastOwnIndex
    {
        get { return IsRiver ? Positions.Count - 1 : Positions.Count - 2; }
    }

    /// <summary>Exact line or route.</summary>
    public ShapeLineKind Kind { get; }

    /// <summary>The junction at the start, or null for a river.</summary>
    public string? StartPointId { get; }

    /// <summary>The junction at the end, or null for a river.</summary>
    public string? EndPointId { get; }

    /// <summary>Every position from start to end, in map units (at least 2).</summary>
    public IReadOnlyList<Position> Positions { get; }

    /// <summary>The node at a position of this line: a junction at either end, an inner node elsewhere.</summary>
    /// <param name="index">From 0 to Positions.Count - 1.</param>
    /// <returns>The node.</returns>
    public ShapeNode NodeAt(int index)
    {
        if (IsRiver)
        {
            return new ShapeNode(null, BorderId, index);
        }

        if (index == 0)
        {
            return new ShapeNode(StartPointId, null, -1);
        }

        if (index == Positions.Count - 1)
        {
            return new ShapeNode(EndPointId, null, -1);
        }

        return new ShapeNode(null, BorderId, index);
    }
}
