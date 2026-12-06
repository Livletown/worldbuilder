// SplitProvinceCommand.cs
//
// WHAT: the command "split province" (step 10d): draws every line of a
// split plan (SplitPlan.cs) on the map, then names the new provinces
// "Name 1", "Name 2"... in reading order (spec 5.1). ONE command, so one
// Undo takes back the whole split (spec 5.3, CLAUDE.md rule 6).
//
// HOW: each planned line is drawn exactly as the pen would draw it
// (DrawLineCommand of 1.5: snap the ends, generate the styled line, calm
// it if it would cross other borders, add it). Lines along a river have no
// style, so they sit exactly on the river. A line the map refuses is
// skipped: its two provinces simply stay one, and the message says so.
// A border drawn in pieces (along a river) whose other piece was refused
// would leave a loose line inside a province: such loose ends are erased
// (SplitCleanup.RemoveLooseEnds).
//
// SLIVERS: where a styled line wanders across a line drawn before it,
// tiny extra provinces appear. They are joined to their neighbours
// (SplitCleanup.cs), so the split makes the planned provinces only.
//
// VALUES: the new provinces get the split province's values at every
// date. Nothing to do here: MapEditor gives every new piece of a cut
// province its values, with their whole history (AttributeInheritance in
// 1.5, the same rule as for a line drawn with the pen).
//
// RECIPES (decision 8b): every new styled border keeps a recipe (0.17.2,
// the project owner's rule: a border never loses its style). A softened
// style (SplitStyles.cs) is not a style the file can name, so its recipe
// names the style itself with the roughness multiplied by the softening:
// roughness multiplies the same sideways distances, so made again it is
// nearly as flat (inferred from WalkStyle.cs, not identical). A border cut
// by a later line of the split gets its piece of the recipe (PlacedRecipes.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Splits a province following a plan (see the file header). Example: <c>editor.Execute(new SplitProvinceCommand(plan))</c>.</summary>
public sealed class SplitProvinceCommand : IMapCommand, IMakesRecipes
{
    private readonly SplitPlan plan;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();

    /// <summary>Prepares the command.</summary>
    /// <param name="plan">The plan, from <see cref="SplitPlanner.Plan"/>.</param>
    public SplitProvinceCommand(SplitPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        this.plan = plan;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Split province"; }
    }

    /// <summary>After Apply: how many planned lines the map refused (their provinces stayed joined).</summary>
    public int SkippedLines { get; private set; }

    /// <summary>After Apply: the IDs of the provinces made by the split, the old one included, in name order.</summary>
    public IReadOnlyList<string> MadeProvinceIds { get; private set; } = new List<string>();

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
        SkippedLines = 0;
        if (!map.HasProvince(plan.ProvinceId))
        {
            return "The province to split no longer exists.";
        }

        if (!SameOutlines(map.OutlinesOf(plan.ProvinceId), plan.Outlines))
        {
            return "The province changed since the preview was made. Press Re-roll to plan the split again.";
        }

        string oldName = map.GetProvince(plan.ProvinceId).Name;
        HashSet<string> before = new HashSet<string>(StringComparer.Ordinal);
        foreach (Province province in map.Provinces)
        {
            before.Add(province.Id);
        }

        HashSet<string> bordersBefore = new HashSet<string>(StringComparer.Ordinal);
        foreach (Border border in map.Borders)
        {
            bordersBefore.Add(border.Id);
        }

        Dictionary<string, List<Position>> recipeLines = DrawLines(map);
        if (SkippedLines > 0)
        {
            SplitCleanup.RemoveLooseEnds(map, bordersBefore);
        }
        SplitCleanup.JoinSlivers(map, plan, PiecesOf(map, before));
        List<string> made = NameNewProvinces(map, PiecesOf(map, before), oldName);
        if (made.Count < 2)
        {
            return "The province could not be split: the map refused the new borders.";
        }

        MadeProvinceIds = made;
        KeepWholeRecipes(map, recipeLines, made);
        return null;
    }

    // Draws every planned line; gives the final line of each border that got a recipe, by border ID.
    private Dictionary<string, List<Position>> DrawLines(ProvinceMap map)
    {
        Dictionary<string, List<Position>> recipeLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);
        foreach (PlannedLine line in plan.Lines)
        {
            // An open line whose ends are closer than the snap distance would
            // be drawn as a closed loop by DrawLineCommand: leave it out (its
            // two provinces stay one, and SplitCleanup tidies up).
            Position first = line.Guide[0];
            Position last = line.Guide[line.Guide.Count - 1];
            if (first != last && SegmentMath.Distance(first, last) <= plan.SnapDistance)
            {
                SkippedLines++;
                continue;
            }

            BorderStyleChoice? choice = line.Style == null ? null : new BorderStyleChoice(line.Style, plan.Roughness, line.Seed);
            DrawLineCommand draw = new DrawLineCommand(line.Guide, plan.SnapDistance, choice);
            if (draw.Apply(map) != null)
            {
                SkippedLines++;
                continue;
            }

            foreach (BorderRecipe drawn in draw.MadeRecipes)
            {
                BorderRecipe recipe = line.KeepsRecipe ? drawn : new BorderRecipe(drawn.BorderId, drawn.Guide, drawn.StyleName,
                    drawn.StyleVersion, drawn.Roughness * line.Softening, drawn.Seed, drawn.Extras);
                madeRecipes.Add(recipe);
                recipeLines[recipe.BorderId] = map.FullLine(map.GetBorder(recipe.BorderId));
            }
        }

        return recipeLines;
    }

    // The provinces the split made: the split province itself and every new one.
    private List<string> PiecesOf(ProvinceMap map, HashSet<string> before)
    {
        List<string> pieces = new List<string>();
        foreach (Province province in map.Provinces)
        {
            if (province.Id == plan.ProvinceId || !before.Contains(province.Id))
            {
                pieces.Add(province.Id);
            }
        }

        return pieces;
    }

    // Names the provinces of the split "Name 1", "Name 2"... by their place in
    // the plan (reading order); gives their IDs in that order.
    private List<string> NameNewProvinces(ProvinceMap map, List<string> pieceIds, string oldName)
    {
        List<(int Number, string Id)> pieces = new List<(int Number, string Id)>();
        foreach (string id in pieceIds)
        {
            int number = SplitCleanup.PlanNumberOf(map, plan, id);
            // A piece the plan does not know (should not happen) is named last.
            pieces.Add((number < 0 ? int.MaxValue : number, id));
        }

        pieces.Sort((a, b) => a.Number != b.Number ? a.Number.CompareTo(b.Number) : string.CompareOrdinal(a.Id, b.Id));
        string baseName = string.IsNullOrWhiteSpace(oldName) ? "Province" : oldName;
        List<string> ids = new List<string>();
        for (int i = 0; i < pieces.Count; i++)
        {
            map.RenameProvince(pieces[i].Id, baseName + " " + (i + 1));
            ids.Add(pieces[i].Id);
        }

        return ids;
    }

    // Keeps the recipes of borders still whole at the end; a border that a
    // later line cut or changed gets its piece of the recipe instead
    // (PlacedRecipes.cs), so no new border loses its style.
    private void KeepWholeRecipes(ProvinceMap map, Dictionary<string, List<Position>> recipeLines, List<string> pieces)
    {
        List<(BorderRecipe Recipe, List<Position> Line)> wholes = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (BorderRecipe recipe in madeRecipes)
        {
            wholes.Add((recipe, recipeLines[recipe.BorderId]));
        }

        madeRecipes.RemoveAll(recipe => !map.HasBorder(recipe.BorderId)
            || !SameLine(map.FullLine(map.GetBorder(recipe.BorderId)), recipeLines[recipe.BorderId]));
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (BorderRecipe recipe in madeRecipes)
        {
            kept.Add(recipe.BorderId);
        }

        foreach (BorderRecipe piece in PlacedRecipes.For(map, pieces, wholes, RecipePieces.EndTolerance))
        {
            if (kept.Add(piece.BorderId))
            {
                madeRecipes.Add(piece);
            }
        }
    }

    private static bool SameOutlines(IReadOnlyList<IReadOnlyList<Position>> first, IReadOnlyList<IReadOnlyList<Position>> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (!SameLine(first[i], second[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameLine(IReadOnlyList<Position> first, IReadOnlyList<Position> second)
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
