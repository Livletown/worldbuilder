// ShapeNodes.cs
//
// WHAT: the nodes the Edit shape tool (step 10e) shows for the provinces
// being edited: one "line" per border around them, with its nodes. Lone
// lines (borders with no province) and rivers can be edited too (after
// 0.15.0, the project owner's request "editing rivers and lone edges"):
// a lone line is a border like any other; a river is a line of its own,
// whose two ends are ordinary nodes (it meets no other line there).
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
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Presentation.EditingTools;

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
                count += line.LastOwnIndex - line.FirstOwnIndex + 1;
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
        return Build(map, provinceIds, Array.Empty<string>(), Array.Empty<River>(), recipeOf, routes);
    }

    /// <summary>Finds the lines of some provinces, lone lines and rivers.</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceIds">The provinces being edited (IDs that no longer exist are skipped).</param>
    /// <param name="borderIds">More borders to show (lone lines; IDs that no longer exist are skipped).</param>
    /// <param name="rivers">The rivers being edited.</param>
    /// <param name="recipeOf">A border ID -> its recipe, or null.</param>
    /// <param name="routes">True: a border or river with a recipe shows its route; false: its exact line.</param>
    /// <returns>The lines and nodes.</returns>
    public static ShapeNodes Build(ProvinceMap map, IEnumerable<string> provinceIds, IEnumerable<string> borderIds,
        IEnumerable<River> rivers, Func<string, BorderRecipe?> recipeOf, bool routes)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(borderIds);
        ArgumentNullException.ThrowIfNull(rivers);
        ArgumentNullException.ThrowIfNull(recipeOf);
        SortedSet<string> shownBorders = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string borderId in borderIds)
        {
            if (map.HasBorder(borderId))
            {
                shownBorders.Add(borderId);
            }
        }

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
                    shownBorders.Add(step.BorderId);
                }
            }
        }

        ShapeNodes nodes = new ShapeNodes();
        foreach (string borderId in shownBorders)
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

        foreach (River river in rivers)
        {
            bool showRoute = routes && river.Recipe != null && river.Recipe.Guide.Count >= 2;
            ShapeLine line = showRoute
                ? new ShapeLine(river.Id, ShapeLineKind.Route, null, null, RouteOf(river))
                : new ShapeLine(river.Id, ShapeLineKind.Exact, null, null, river.Line);
            nodes.lines.Add(line);
            nodes.lineOfBorder[river.Id] = line;
        }

        return nodes;
    }

    // A river's route, with its ends exactly on the river's ends.
    private static List<Position> RouteOf(River river)
    {
        List<Position> guide = new List<Position>(river.Recipe!.Guide);
        guide[0] = river.Line[0];
        guide[guide.Count - 1] = river.Line[river.Line.Count - 1];
        return guide;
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
        if (line == null || node.Index < line.FirstOwnIndex || node.Index > line.LastOwnIndex)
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
            for (int i = line.FirstOwnIndex; i <= line.LastOwnIndex; i++)
            {
                all.Add(new KeyValuePair<ShapeNode, Position>(line.NodeAt(i), line.Positions[i]));
            }
        }

        allNodes = all;
        return all;
    }
}
