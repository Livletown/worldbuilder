// ReshapeBordersCommand.cs
//
// WHAT: the command "edit shape" (step 10e): the nodes the user dragged,
// added or deleted with the Edit shape tool, applied to the map as one
// undo step. Borders change in place (ProvinceMap.ReshapeBorders in 1.1):
// every province keeps its ID, name and values, and a border shared by two
// provinces changes for both.
//
// TWO KINDS OF NODES (the project owner's choice, 5 December 2026: "both,
// with a Route/Nodes switch"):
//   - exact nodes: the positions of the border's final line, changed as
//     they are. Since 0.17.2 the border keeps its recipe (style, roughness,
//     seed, route with its ends on the new junctions: MapEditorRecipes.cs,
//     the project owner's rule "a border never loses its style"); made
//     again later, it follows the route, not the edited nodes;
//   - route nodes: the rough guide a styled border was generated from (its
//     recipe, step 5). The style generates the border again from the new
//     guide, with the same roughness and seed, so it keeps its look; the
//     border keeps a recipe (with the new guide).
// When a junction moves in route mode, every border ending there that has
// a recipe is generated again too (its guide's end moved with it).
//
// WHY: the project owner asked to edit a province "like editing a polygon in
// Inkscape" (5 December 2026).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves nodes of borders (see the file header). Example: move junction
/// "p-3" to (12, 0): <c>new ReshapeBordersCommand(moves, exact, guides, null, 0.01)</c>.
/// </summary>
public sealed class ReshapeBordersCommand : IMapCommand, IMakesRecipes
{
    private readonly Dictionary<string, Position> movedPoints;
    private readonly Dictionary<string, List<Position>> exactLines;
    private readonly Dictionary<string, List<Position>> newGuides;
    private readonly BorderRestyler? restyler;
    private readonly double touchDistance;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();

    /// <summary>Creates the command.</summary>
    /// <param name="movedPoints">Junction point ID -> its new position.</param>
    /// <param name="exactLines">Border ID -> its new inner line (exact nodes, ends not included).</param>
    /// <param name="newGuides">Border ID -> its new route (guide), from its start to its end; the ends are
    /// replaced by the junctions' (new) positions. Only for borders that have a recipe.</param>
    /// <param name="restyler">Generates styled borders (needed for new guides; also, when given, the borders
    /// with a recipe at a moved junction are generated again). Null: exact nodes only.</param>
    /// <param name="touchDistance">Closer than this (map units) counts as touching: the fine snap distance
    /// (<see cref="FineSnap"/>). Above 0.</param>
    public ReshapeBordersCommand(IReadOnlyDictionary<string, Position> movedPoints,
        IReadOnlyDictionary<string, List<Position>> exactLines, IReadOnlyDictionary<string, List<Position>> newGuides,
        BorderRestyler? restyler, double touchDistance)
    {
        ArgumentNullException.ThrowIfNull(movedPoints);
        ArgumentNullException.ThrowIfNull(exactLines);
        ArgumentNullException.ThrowIfNull(newGuides);
        if (!double.IsFinite(touchDistance) || touchDistance <= 0)
        {
            throw new ArgumentException("The touch distance must be above 0.", nameof(touchDistance));
        }

        this.movedPoints = new Dictionary<string, Position>(movedPoints, StringComparer.Ordinal);
        this.exactLines = Copy(exactLines);
        this.newGuides = Copy(newGuides);
        this.restyler = restyler;
        this.touchDistance = touchDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Edit shape"; }
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        madeRecipes.Clear();
        BorderReshape reshape = new BorderReshape();
        foreach (KeyValuePair<string, Position> entry in movedPoints)
        {
            if (!map.HasPoint(entry.Key))
            {
                return "A node no longer exists (the map changed meanwhile).";
            }

            reshape.MovePoint(entry.Key, entry.Value);
        }

        foreach (KeyValuePair<string, List<Position>> entry in exactLines)
        {
            reshape.SetInnerLine(entry.Key, entry.Value);
        }

        string? problem = AddRoutes(map, reshape);
        if (problem != null)
        {
            return problem;
        }

        ProvinceChanges changes = map.ReshapeBorders(reshape, touchDistance);
        if (changes.WasRefused)
        {
            madeRecipes.Clear();
            return changes.RefusalReason;
        }

        return null;
    }

    // The styled borders generated again: those with a new route, then (in
    // route mode) those with a recipe at a moved junction.
    private string? AddRoutes(ProvinceMap map, BorderReshape reshape)
    {
        if (newGuides.Count > 0 && restyler == null)
        {
            throw new InvalidOperationException("A new route needs a restyler.");
        }

        foreach (KeyValuePair<string, List<Position>> entry in newGuides)
        {
            if (!map.HasBorder(entry.Key))
            {
                return "A border no longer exists (the map changed meanwhile).";
            }

            BorderRecipe? recipe = restyler!.RecipeOf(entry.Key);
            if (recipe == null)
            {
                return "A border has no route any more; switch to exact nodes to edit it.";
            }

            if (!Regenerate(map, reshape, recipe, entry.Value))
            {
                return "The style could not make a clean border from this route (it would touch itself, "
                    + "or the style is unknown). Move the route nodes differently, or switch to exact nodes.";
            }
        }

        if (restyler == null)
        {
            return null;
        }

        foreach (string borderId in BordersAtMovedPoints(map))
        {
            BorderRecipe? recipe = restyler.RecipeOf(borderId);
            if (recipe != null && !newGuides.ContainsKey(borderId) && !exactLines.ContainsKey(borderId))
            {
                // If this fails, the border simply keeps its line: its end moves alone.
                Regenerate(map, reshape, recipe, recipe.Guide);
            }
        }

        return null;
    }

    // Generates one border from a guide whose ends are set on the junctions'
    // new places; true when done.
    private bool Regenerate(ProvinceMap map, BorderReshape reshape, BorderRecipe recipe, IReadOnlyList<Position> guide)
    {
        if (guide.Count < 2)
        {
            return false;
        }

        Border border = map.GetBorder(recipe.BorderId);
        List<Position> ends = new List<Position>(guide);
        ends[0] = PlaceOf(map, border.StartPointId);
        ends[ends.Count - 1] = PlaceOf(map, border.EndPointId);
        (List<Position> Line, BorderRecipe Recipe)? made = restyler!.FromGuide(recipe, ends, 2 * touchDistance);
        if (made == null)
        {
            return false;
        }

        List<Position> line = made.Value.Line;
        reshape.SetInnerLine(border.Id, line.GetRange(1, line.Count - 2));
        madeRecipes.Add(made.Value.Recipe);
        return true;
    }

    private Position PlaceOf(ProvinceMap map, string pointId)
    {
        return movedPoints.TryGetValue(pointId, out Position moved) ? moved : map.GetPoint(pointId).Position;
    }

    // The borders ending at a moved junction, sorted (so the result never depends on dictionary order).
    private List<string> BordersAtMovedPoints(ProvinceMap map)
    {
        SortedSet<string> ids = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string pointId in movedPoints.Keys)
        {
            foreach (string borderId in map.BorderIdsAt(pointId))
            {
                ids.Add(borderId);
            }
        }

        return new List<string>(ids);
    }

    private static Dictionary<string, List<Position>> Copy(IReadOnlyDictionary<string, List<Position>> lines)
    {
        Dictionary<string, List<Position>> copy = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, List<Position>> entry in lines)
        {
            copy.Add(entry.Key, new List<Position>(entry.Value));
        }

        return copy;
    }
}
