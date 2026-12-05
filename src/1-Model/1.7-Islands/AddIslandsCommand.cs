// AddIslandsCommand.cs
//
// WHAT: the command "add islands" (step 13): draws the coast of every
// island of a plan (IslandPlan.cs), then splits each island into its
// share of provinces. ONE command, so one Undo takes everything back
// (CLAUDE.md rule 6).
//
// HOW:
//  1. Each coast is drawn exactly as the pen would draw a closed line in
//     the chosen coast style (DrawLineCommand of 1.5): the style adds
//     bays and capes, and calms down if it would touch other borders.
//     A closed line in empty space makes a new province: the island.
//  2. An island with more than one province is split with the split
//     tool's planner and command (subset 1.6), "grow from centres", in
//     the inland style. An island the planner finds too thin for its
//     share stays one province and is counted (UnsplitIslands). If the
//     split command itself refuses (rare), the whole command is refused,
//     so MapEditor puts the map back: nothing is ever left half split.
//
// RECIPES (decision 8b): the coasts drawn whole keep their recipe, like a
// line drawn with the pen; the split's borders keep theirs as the split
// command decides.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>Adds the islands of a plan. Example: <c>editor.Execute(new AddIslandsCommand(plan))</c>.</summary>
public sealed class AddIslandsCommand : IMapCommand, IMakesRecipes
{
    private readonly IslandPlan plan;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private readonly Dictionary<string, List<Position>> recipeLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="plan">The plan, from <see cref="IslandPlanner.Plan"/>.</param>
    public AddIslandsCommand(IslandPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        this.plan = plan;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return plan.Outlines.Count == 1 ? "Add island" : "Add islands"; }
    }

    /// <summary>After Apply: the IDs of every province made (all islands, all their provinces).</summary>
    public IReadOnlyList<string> MadeProvinceIds { get; private set; } = new List<string>();

    /// <summary>After Apply: how many islands could not be split into their share of provinces (they stayed one province).</summary>
    public int UnsplitIslands { get; private set; }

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
        recipeLines.Clear();
        UnsplitIslands = 0;
        if (plan.Outlines.Count == 0)
        {
            return "No island fits here: each one would cross or cover borders already on the map.";
        }

        HashSet<string> before = ProvinceIds(map);
        int drawn = 0;
        for (int i = 0; i < plan.Outlines.Count; i++)
        {
            string? islandId = DrawCoast(map, plan.Outlines[i], plan.CoastSeed(i));
            if (islandId == null)
            {
                continue;
            }

            drawn++;
            if (plan.ProvinceCounts[i] > 1)
            {
                string? refused = SplitIsland(map, islandId, plan.ProvinceCounts[i], i);
                if (refused != null)
                {
                    // The split command may have drawn some lines before it
                    // refused. Refusing the whole command lets MapEditor put
                    // the map back exactly as it was (nothing half done).
                    return "Island " + (i + 1) + " could not be split into " + plan.ProvinceCounts[i]
                        + " provinces (" + refused + ") Try fewer provinces or Re-roll.";
                }
            }
        }

        if (drawn == 0)
        {
            return "The map refused the islands' coasts.";
        }

        List<string> made = new List<string>();
        foreach (Province province in map.Provinces)
        {
            if (!before.Contains(province.Id))
            {
                made.Add(province.Id);
            }
        }

        MadeProvinceIds = made;
        KeepWholeRecipes(map);
        return null;
    }

    // Draws one coast; gives the new island's province ID, or null when the map refused it.
    private string? DrawCoast(ProvinceMap map, IReadOnlyList<Position> outline, int seed)
    {
        HashSet<string> before = ProvinceIds(map);
        IslandSettings settings = plan.Settings;
        BorderStyleChoice? style = settings.CoastStyle == null
            ? null
            : new BorderStyleChoice(settings.CoastStyle, settings.Roughness, seed);
        DrawLineCommand draw = new DrawLineCommand(outline, plan.SnapDistance, style);
        if (draw.Apply(map) != null)
        {
            return null;
        }

        AddRecipes(map, draw.MadeRecipes);

        // A closed line in empty space makes exactly one new province: the island.
        string? found = null;
        foreach (Province province in map.Provinces)
        {
            if (!before.Contains(province.Id))
            {
                found = province.Id;
                break;
            }
        }

        return found;
    }

    // Splits one island; gives null when done (or when the island is too
    // small to split at all: it then stays one province, nothing was drawn),
    // or why the split command refused after it may have started drawing.
    private string? SplitIsland(ProvinceMap map, string islandId, int count, int index)
    {
        IslandSettings settings = plan.Settings;
        SplitSettings split = new SplitSettings
        {
            Number = count,
            Method = SplitMethod.GrowFromCentres,
            Style = settings.InlandStyle,
            Roughness = settings.Roughness,
            // Each island its own random draw, still repeatable.
            Seed = unchecked(settings.Seed * 31 + index),
        };
        try
        {
            SplitPlan splitPlan = SplitPlanner.Plan(map, islandId, new List<IReadOnlyList<Position>>(), split);
            SplitProvinceCommand command = new SplitProvinceCommand(splitPlan);
            string? refused = command.Apply(map);
            if (refused != null)
            {
                return refused;
            }

            AddRecipes(map, command.MadeRecipes);
        }
        catch (ArgumentException)
        {
            // "Too thin or too small to split", found by the planner before
            // anything is drawn: the island stays one province.
            UnsplitIslands++;
        }

        return null;
    }

    // Keeps the recipes, with the line each border had when it was made.
    private void AddRecipes(ProvinceMap map, IReadOnlyList<BorderRecipe> recipes)
    {
        foreach (BorderRecipe recipe in recipes)
        {
            madeRecipes.Add(recipe);
            recipeLines[recipe.BorderId] = map.FullLine(map.GetBorder(recipe.BorderId));
        }
    }

    // Drops the recipes of borders that a later line cut or changed (a
    // coast is cut where the island's inland borders meet it): a recipe
    // would rebuild the whole coast, not the piece that is left.
    private void KeepWholeRecipes(ProvinceMap map)
    {
        madeRecipes.RemoveAll(recipe => !map.HasBorder(recipe.BorderId)
            || !SameLine(map.FullLine(map.GetBorder(recipe.BorderId)), recipeLines[recipe.BorderId]));
    }

    private static bool SameLine(List<Position> first, List<Position> second)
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

    private static HashSet<string> ProvinceIds(ProvinceMap map)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Province province in map.Provinces)
        {
            ids.Add(province.Id);
        }

        return ids;
    }
}
