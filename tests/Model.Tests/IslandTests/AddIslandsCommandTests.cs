// AddIslandsCommandTests.cs
//
// WHAT: tests of the "add islands" command (step 13) on real maps: one
// island becomes one province, a group of islands with provinces is split
// as asked, everything goes in one undo step, existing land is untouched,
// and a plan with no island is refused in plain words.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.IslandTests;

public sealed class AddIslandsCommandTests
{
    [Fact]
    public void One_island_becomes_one_new_province_in_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        IslandPlan plan = IslandPlanner.Plan(editor.Map, new Position(500, 500), new IslandSettings { Seed = 2 }, 2);
        AddIslandsCommand command = new AddIslandsCommand(plan);

        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Single(command.MadeProvinceIds);
        Assert.Equal(1, editor.History.UndoCount);
        Assert.Equal("Add island", editor.History.NextUndoName);
        Assert.Equal(command.MadeProvinceIds[0], editor.Map.FindProvinceAt(new Position(500, 500)));
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));

        editor.Undo();
        Assert.Equal(0, editor.Map.ProvinceCount);
    }

    [Fact]
    public void A_group_of_islands_gets_its_provinces_and_leaves_old_land_alone()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(300, 0), new(300, 300), new(0, 300), new(0, 0) }, 2));
        string oldLand = editor.Map.FindProvinceAt(new Position(150, 150))!;
        IslandSettings settings = new IslandSettings { Radius = 150, IslandCount = 4, Provinces = 12, Seed = 5 };
        IslandPlan plan = IslandPlanner.Plan(editor.Map, new Position(1200, 600), settings, 2);
        AddIslandsCommand command = new AddIslandsCommand(plan);

        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        int wished = 0;
        foreach (int count in plan.ProvinceCounts)
        {
            wished += count;
        }

        Assert.True(wished >= 12);
        Assert.Equal(0, command.UnsplitIslands);
        Assert.Equal(wished, command.MadeProvinceIds.Count);
        Assert.True(editor.Map.HasProvince(oldLand));
        Assert.Equal(oldLand, editor.Map.FindProvinceAt(new Position(150, 150)));
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));
        Assert.Equal("Add islands", editor.History.NextUndoName);

        // Every recipe the map kept still names a border that exists.
        foreach (BorderRecipe recipe in editor.ToDocument().Recipes)
        {
            Assert.True(editor.Map.HasBorder(recipe.BorderId));
        }

        editor.Undo();
        Assert.Equal(1, editor.Map.ProvinceCount);
    }

    [Fact]
    public void A_split_island_coast_keeps_a_recipe_on_every_piece()
    {
        // Fix after 0.15.0 (stretched details when resizing): the coast cut
        // by the island's inland borders keeps its style in piece recipes.
        MapEditor editor = new MapEditor();
        IslandSettings settings = new IslandSettings { Radius = 200, IslandCount = 1, Provinces = 4, Seed = 3 };
        IslandPlan plan = IslandPlanner.Plan(editor.Map, new Position(600, 600), settings, 2);

        Assert.True(editor.Execute(new AddIslandsCommand(plan)).WasDone);

        int coastPieces = 0;
        foreach (Border border in editor.Map.Borders)
        {
            bool coast = editor.Map.FindProvinceAt(new Position(0, 0)) == null && IsCoast(editor.Map, border.Id);
            if (coast && editor.Map.FullLine(border).Count > 2)
            {
                coastPieces++;
                Assert.NotNull(editor.FindRecipe(border.Id));
            }
        }

        Assert.True(coastPieces >= 2, "expected the coast in several pieces, found " + coastPieces);
    }

    [Fact]
    public void Two_groups_are_added_in_one_step_and_a_covered_island_is_left_out()
    {
        MapEditor editor = new MapEditor();
        IslandSettings settings = new IslandSettings { Radius = 100, IslandCount = 1, Provinces = 1, Seed = 1 };
        IslandPlan first = IslandPlanner.Plan(editor.Map, new Position(300, 300), settings, 2);
        IslandPlan far = IslandPlanner.Plan(editor.Map, new Position(900, 300), settings with { Seed = 2 }, 2);
        IslandPlan same = IslandPlanner.Plan(editor.Map, new Position(310, 300), settings with { Seed = 3 }, 2);
        AddIslandsCommand command = new AddIslandsCommand(new[] { first, far, same });

        Assert.True(editor.Execute(command).WasDone);

        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(1, command.LeftOut);
        Assert.Equal(1, editor.History.UndoCount);
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));
    }

    // True when only one province uses the border (the other side is sea).
    private static bool IsCoast(ProvinceMap map, string borderId)
    {
        int users = 0;
        foreach (Province province in map.Provinces)
        {
            foreach (ProvinceRing ring in province.Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    users += step.BorderId == borderId ? 1 : 0;
                }
            }
        }

        return users == 1;
    }

    [Fact]
    public void An_island_inside_a_province_becomes_a_lake_island_and_the_province_keeps_its_ID()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(600, 0), new(600, 400), new(0, 400), new(0, 0) }, 2));
        string land = editor.Map.FindProvinceAt(new Position(20, 20))!;
        IslandPlan plan = IslandPlanner.Plan(editor.Map, new Position(300, 200), new IslandSettings { Radius = 80, Provinces = 3, Seed = 3 }, 2);
        Assert.Single(plan.Outlines);
        AddIslandsCommand command = new AddIslandsCommand(plan);

        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(land, editor.Map.FindProvinceAt(new Position(20, 20)));
        Assert.DoesNotContain(land, command.MadeProvinceIds);
        Assert.Equal(3, command.MadeProvinceIds.Count);
        Assert.Contains(editor.Map.FindProvinceAt(new Position(300, 200)), command.MadeProvinceIds);
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));
    }

    [Fact]
    public void Each_island_of_a_group_gets_its_own_coast_draw()
    {
        IslandPlan plan = new IslandPlan(new List<IReadOnlyList<Position>>(), new List<int>(), 0, new IslandSettings { Seed = 5 }, 2);

        Assert.Equal(85, plan.CoastSeed(0));
        Assert.NotEqual(plan.CoastSeed(0), plan.CoastSeed(1));
    }

    [Fact]
    public void A_plan_without_islands_is_refused_in_plain_words()
    {
        MapEditor editor = new MapEditor();
        IslandPlan empty = new IslandPlan(new List<IReadOnlyList<Position>>(), new List<int>(), 3, new IslandSettings(), 2);

        CommandResult result = editor.Execute(new AddIslandsCommand(empty));

        Assert.False(result.WasDone);
        Assert.Contains("No island fits here", result.RefusalReason);
    }
}
