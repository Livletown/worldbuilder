// ShapeNodes.cs
//
// WHAT: the nodes the Edit shape tool (step 10e) shows for the provinces
// being edited: one "line" per border around them, with its nodes.
//   - junction nodes: where borders meet (the ends of every line). One
//     junction is one node, even when several lines end there;
//   - inner nodes: the positions between a line's two ends.
// A line is either the border's EXACT line (its final positions), or, in
// route mode and for a border that still has a recipe, its ROUTE: the rough
// guide the style generated the border from (step 5, decision 8b).
//
// WHY A SEPARATE CLASS: the tool (ShapeTool.cs) only has to ask "which
// node is here?" and "where is this node?"; how nodes are found from the
// map and the recipes is kept here, in one place.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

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

/// <summary>One border as the Edit shape tool shows it.</summary>
public sealed class ShapeLine
{
    /// <summary>Creates a line.</summary>
    /// <param name="borderId">The border.</param>
    /// <param name="kind">Exact line or route.</param>
    /// <param name="startPointId">The junction at its start.</param>
    /// <param name="endPointId">The junction at its end (the same for a loop).</param>
    /// <param name="positions">Every position from start to end. Copied.</param>
    public ShapeLine(string borderId, ShapeLineKind kind, string startPointId, string endPointId, IEnumerable<Position> positions)
    {
        BorderId = borderId;
        Kind = kind;
        StartPointId = startPointId;
        EndPointId = endPointId;
        Positions = new List<Position>(positions);
    }

    /// <summary>The border's ID.</summary>
    public string BorderId { get; }

    /// <summary>Exact line or route.</summary>
    public ShapeLineKind Kind { get; }

    /// <summary>The junction at the start.</summary>
    public string StartPointId { get; }

    /// <summary>The junction at the end.</summary>
    public string EndPointId { get; }

    /// <summary>Every position from start to end, in map units (at least 2).</summary>
    public IReadOnlyList<Position> Positions { get; }

    /// <summary>The node at a position of this line: a junction at either end, an inner node elsewhere.</summary>
    /// <param name="index">From 0 to Positions.Count - 1.</param>
    /// <returns>The node.</returns>
    public ShapeNode NodeAt(int index)
    {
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

/// <summary>The lines and nodes of the provinces being edited (see the file header).</summary>
public sealed class ShapeNodes
{
    private readonly List<ShapeLine> lines = new List<ShapeLine>();
    private readonly Dictionary<string, ShapeLine> lineOfBorder = new Dictionary<string, ShapeLine>(StringComparer.Ordinal);
    private readonly Dictionary<string, Position> junctions = new Dictionary<string, Position>(StringComparer.Ordinal);
    private List<KeyValuePair<ShapeNode, Position>>? allNodes;  // made on first use, then kept (the nodes never change)

    private ShapeNodes()
    {
    }

    /// <summary>The lines, one per border around the provinces, sorted by border ID.</summary>
    public IReadOnlyList<ShapeLine> Lines
    {
        get { return lines; }
    }

    /// <summary>How many nodes there are (each junction once).</summary>
    public int NodeCount
    {
        get
        {
            int count = junctions.Count;
            foreach (ShapeLine line in lines)
            {
                count += line.Positions.Count - 2;
            }

            return count;
        }
    }

    /// <summary>Finds the lines of some provinces.</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceIds">The provinces being edited (IDs that no longer exist are skipped).</param>
    /// <param name="recipeOf">A border ID -> its recipe, or null.</param>
    /// <param name="routes">True: a border with a recipe shows its route; false: every border shows its exact line.</param>
    /// <returns>The lines and nodes.</returns>
    public static ShapeNodes Build(ProvinceMap map, IEnumerable<string> provinceIds, Func<string, BorderRecipe?> recipeOf, bool routes)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(recipeOf);
        SortedSet<string> borderIds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                continue;
            }

            foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    borderIds.Add(step.BorderId);
                }
            }
        }

        ShapeNodes nodes = new ShapeNodes();
        foreach (string borderId in borderIds)
        {
            Border border = map.GetBorder(borderId);
            List<Position> exact = map.FullLine(border);
            BorderRecipe? recipe = routes ? recipeOf(borderId) : null;
            ShapeLine line;
            if (recipe != null && recipe.Guide.Count >= 2)
            {
                // The route's ends are put exactly on the junctions (the guide
                // was drawn there, within rounding).
                List<Position> guide = new List<Position>(recipe.Guide);
                guide[0] = exact[0];
                guide[guide.Count - 1] = exact[exact.Count - 1];
                line = new ShapeLine(borderId, ShapeLineKind.Route, border.StartPointId, border.EndPointId, guide);
            }
            else
            {
                line = new ShapeLine(borderId, ShapeLineKind.Exact, border.StartPointId, border.EndPointId, exact);
            }

            nodes.lines.Add(line);
            nodes.lineOfBorder.Add(borderId, line);
            nodes.junctions[border.StartPointId] = exact[0];
            nodes.junctions[border.EndPointId] = exact[exact.Count - 1];
        }

        return nodes;
    }

    /// <summary>The line of a border, or null when it is not shown.</summary>
    /// <param name="borderId">The border.</param>
    /// <returns>The line, or null.</returns>
    public ShapeLine? LineOf(string borderId)
    {
        return lineOfBorder.TryGetValue(borderId, out ShapeLine? line) ? line : null;
    }

    /// <summary>Where a node is, in map units, or null when it is not shown.</summary>
    /// <param name="node">The node.</param>
    /// <returns>Its position, or null.</returns>
    public Position? PositionOf(ShapeNode node)
    {
        if (node.PointId != null)
        {
            return junctions.TryGetValue(node.PointId, out Position at) ? at : null;
        }

        ShapeLine? line = node.BorderId == null ? null : LineOf(node.BorderId);
        if (line == null || node.Index < 1 || node.Index > line.Positions.Count - 2)
        {
            return null;
        }

        return line.Positions[node.Index];
    }

    /// <summary>Every node with its position: the junctions first (sorted by ID), then each line's inner nodes.</summary>
    /// <returns>The list (made once; do not change it).</returns>
    public IReadOnlyList<KeyValuePair<ShapeNode, Position>> AllNodes()
    {
        if (allNodes != null)
        {
            return allNodes;
        }

        List<KeyValuePair<ShapeNode, Position>> all = new List<KeyValuePair<ShapeNode, Position>>();
        List<string> junctionIds = new List<string>(junctions.Keys);
        junctionIds.Sort(string.CompareOrdinal);
        foreach (string id in junctionIds)
        {
            all.Add(new KeyValuePair<ShapeNode, Position>(new ShapeNode(id, null, -1), junctions[id]));
        }

        foreach (ShapeLine line in lines)
        {
            for (int i = 1; i < line.Positions.Count - 1; i++)
            {
                all.Add(new KeyValuePair<ShapeNode, Position>(line.NodeAt(i), line.Positions[i]));
            }
        }

        allNodes = all;
        return all;
    }
}
