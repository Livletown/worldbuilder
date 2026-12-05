// AddIslandsCommand.cs
//
// WHAT: the command "add islands" (step 13): draws the coast of every
// island of a plan (IslandPlan.cs), then splits each island into its
// share of provinces. ONE command, so one Undo takes everything back
// (CLAUDE.md rule 6). Several plans (groups placed at different spots,
// after 0.15.0: "more than one island at a time") are added in order; an
// island of a later group that an earlier group now covers or touches is
// left out (counted in LeftOut).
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
// command decides. A coast cut by the island's inland borders gives each
// piece its part of the recipe (RecipePieces.cs, subset 1.5), so a later
// resize can make the coast's details again instead of stretching them.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>Adds the islands of a plan. Example: <c>editor.Execute(new AddIslandsCommand(plan))</c>.</summary>
public sealed partial class AddIslandsCommand : IMapCommand, IMakesRecipes
{
    private readonly List<IslandPlan> plans;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private readonly Dictionary<string, List<Position>> recipeLines = new Dictionary<string, List<Position>>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="plan">The plan, from <see cref="IslandPlanner.Plan"/>.</param>
    public AddIslandsCommand(IslandPlan plan)
        : this(new[] { plan })
    {
    }

    /// <summary>Prepares the command for several groups at once, added in order.</summary>
    /// <param name="plans">The plans, at least one.</param>
    /// <exception cref="ArgumentException">No plan.</exception>
    public AddIslandsCommand(IEnumerable<IslandPlan> plans)
    {
        ArgumentNullException.ThrowIfNull(plans);
        this.plans = new List<IslandPlan>(plans);
        if (this.plans.Count == 0)
        {
            throw new ArgumentException("Give at least one plan.", nameof(plans));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return plans.Count == 1 && plans[0].Outlines.Count == 1 ? "Add island" : "Add islands"; }
    }

    /// <summary>After Apply: how many islands of later groups were left out because earlier groups covered or touched them.</summary>
    public int LeftOut { get; private set; }

    /// <summary>After Apply: how many islands were really drawn (left-out ones and coasts the map refused are not counted).</summary>
    public int AddedIslands { get; private set; }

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
        LeftOut = 0;
        AddedIslands = 0;
        HashSet<string> before = ProvinceIds(map);
        int drawn = 0;
        for (int p = 0; p < plans.Count; p++)
        {
            string? refused = AddPlan(map, plans[p], p > 0, ref drawn);
            if (refused != null)
            {
                return refused;
            }
        }

        AddedIslands = drawn;

        if (drawn == 0)
        {
            return LeftOut > 0 || plans.TrueForAll(one => one.Outlines.Count == 0)
                ? "No island fits here: each one would cross or cover borders already on the map."
                : "The map refused the islands' coasts.";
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

    // Adds the islands of one plan; "checkAgain": a later group,
    // whose islands are checked again against the islands just added.
    // Null when done, or why the whole command must be refused.
    private string? AddPlan(ProvinceMap map, IslandPlan plan, bool checkAgain, ref int drawn)
    {
        for (int i = 0; i < plan.Outlines.Count; i++)
        {
            if (checkAgain && !IslandPlanner.FitsOnMap(map, plan.Outlines[i], plan.SnapDistance))
            {
                LeftOut++;
                continue;
            }

            string? islandId = DrawCoast(map, plan, plan.Outlines[i], plan.CoastSeed(i));
            if (islandId == null)
            {
                continue;
            }

            drawn++;
            if (plan.ProvinceCounts[i] > 1)
            {
                string? refused = SplitIsland(map, plan, islandId, plan.ProvinceCounts[i], i);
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

        return null;
    }

    // Draws one coast; gives the new island's province ID, or null when the map refused it.
    private string? DrawCoast(ProvinceMap map, IslandPlan plan, IReadOnlyList<Position> outline, int seed)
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
    private string? SplitIsland(ProvinceMap map, IslandPlan plan, string islandId, int count, int index)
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
