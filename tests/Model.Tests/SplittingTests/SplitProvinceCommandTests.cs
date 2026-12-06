// SplitProvinceCommandTests.cs
//
// WHAT: tests of the "split into provinces" command (step 10d) on a real
// map: the number of provinces, their names, their land, one undo step,
// the neighbour left alone, values copied, and a changed province refused.
//
// WHY: these are the promises of the spec (sections 1, 2, 5) that a user
// sees; the planner's parts are tested in SplitPlannerTests.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.SplittingTests;

public sealed class SplitProvinceCommandTests
{
    [Theory]
    [InlineData(SplitMethod.GrowFromCentres)]
    [InlineData(SplitMethod.StraightCuts)]
    [InlineData(SplitMethod.CurvedCuts)]
    public void A_province_becomes_the_asked_number_of_named_provinces_in_one_undo_step(SplitMethod method)
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        int provincesBefore = editor.Map.ProvinceCount;
        int steps = editor.History.UndoCount;
        SplitSettings settings = new SplitSettings { Number = 8, Method = method, Seed = 3 };
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings);
        Assert.Equal(8, plan.ProvinceCount);

        SplitProvinceCommand command = new SplitProvinceCommand(plan);
        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(0, command.SkippedLines);
        Assert.Equal(provincesBefore + 7, editor.Map.ProvinceCount);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(8, command.MadeProvinceIds.Count);
        for (int i = 0; i < 8; i++)
        {
            Assert.Equal("Land " + (i + 1), editor.Map.GetProvince(command.MadeProvinceIds[i]).Name);
        }

        // The new provinces cover exactly the old one's land.
        Assert.Equal(400 * 300, SplitTestMaps.AreaOf(editor.Map, command.MadeProvinceIds), 6);
        Assert.Empty(ProvinceMap.FindProblems(editor.Map.Points, editor.Map.Borders, editor.Map.Provinces));

        editor.Undo();
        Assert.Equal(provincesBefore, editor.Map.ProvinceCount);
        Assert.Equal("Land", editor.Map.GetProvince(land).Name);
    }

    [Fact]
    public void The_neighbour_and_the_outline_do_not_change()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        string neighbour = editor.Map.FindProvinceAt(new Position(500, 100))!;
        double neighbourArea = SplitTestMaps.AreaOf(editor.Map, new[] { neighbour });
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 12 });

        Assert.True(editor.Execute(new SplitProvinceCommand(plan)).WasDone);

        Assert.Equal(neighbourArea, SplitTestMaps.AreaOf(editor.Map, new[] { neighbour }), 9);
        Assert.StartsWith("Land ", editor.Map.GetProvince(editor.Map.FindProvinceAt(new Position(1, 1))!).Name, StringComparison.Ordinal);
    }

    [Fact]
    public void The_new_provinces_copy_the_values_at_every_date()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        AttributeValue breton = AttributeValue.FromChoice("ch-breton");
        AttributeValue norman = AttributeValue.FromChoice("ch-norman");
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { land }, breton)).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        editor.ShowDate("dt-1066");
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { land }, norman)).WasDone);
        editor.ShowDate(null);
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 5 });

        SplitProvinceCommand command = new SplitProvinceCommand(plan);
        Assert.True(editor.Execute(command).WasDone);

        foreach (string id in command.MadeProvinceIds)
        {
            Assert.Equal(breton, editor.Timed.ValueAt("at-culture", id, null));
            Assert.Equal(norman, editor.Timed.ValueAt("at-culture", id, "dt-1066"));
        }
    }

    [Fact]
    public void A_plan_for_a_province_that_changed_since_is_refused_and_changes_nothing()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 4 });
        Assert.True(editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 200, 300), 1)).WasDone);
        int provinces = editor.Map.ProvinceCount;

        CommandResult result = editor.Execute(new SplitProvinceCommand(plan));

        Assert.False(result.WasDone);
        Assert.Contains("changed", result.RefusalReason, StringComparison.Ordinal);
        Assert.Equal(provinces, editor.Map.ProvinceCount);
    }

    [Fact]
    public void A_province_inside_the_split_one_stays_as_it_is()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        Assert.True(editor.Execute(new DrawLineCommand(Shapes.Line(150, 100, 250, 100, 250, 200, 150, 200, 150, 100), 1)).WasDone);
        string island = editor.Map.FindProvinceAt(new Position(200, 150))!;
        land = editor.Map.FindProvinceAt(new Position(10, 10))!;
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 6, Seed = 9 });

        SplitProvinceCommand command = new SplitProvinceCommand(plan);
        Assert.True(editor.Execute(command).WasDone);

        Assert.Equal(100 * 100, SplitTestMaps.AreaOf(editor.Map, new[] { island }), 6);
        Assert.Equal((400 * 300) - (100 * 100), SplitTestMaps.AreaOf(editor.Map, command.MadeProvinceIds), 6);
        Assert.DoesNotContain(island, command.MadeProvinceIds);
    }

    [Fact]
    public void Loose_ends_left_by_a_refused_piece_are_erased_and_old_borders_kept()
    {
        MapEditor editor = new MapEditor();
        SplitTestMaps.TwoProvinces(editor);
        HashSet<string> before = new HashSet<string>(StringComparer.Ordinal);
        foreach (Border border in editor.Map.Borders)
        {
            before.Add(border.Id);
        }

        // A line that starts on the outline and stops inside: a loose end, then a second piece from its end.
        editor.Map.StartRecording();
        Assert.False(editor.Map.AddLine(Shapes.Line(0, 100, 100, 100), 1).WasRefused);
        Assert.False(editor.Map.AddLine(Shapes.Line(100, 100, 150, 120), 1).WasRefused);
        SplitCleanup.RemoveLooseEnds(editor.Map, before);
        editor.Map.StopRecording();

        // No border ends nowhere any more (the outline may keep an extra point at (0, 100)).
        foreach (Border border in editor.Map.Borders)
        {
            Assert.True(editor.Map.BorderCountAt(border.StartPointId) >= 2);
            Assert.True(editor.Map.BorderCountAt(border.EndPointId) >= 2);
        }

        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [Fact]
    public void Styled_borders_keep_their_recipes_and_softened_ones_a_softer_roughness()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);

        // 4 provinces of about 30,000 km²: sqrt / (4 x 27 km) is above 1, so Clean steps is not softened.
        SplitPlan big = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 4 });
        SplitProvinceCommand command = new SplitProvinceCommand(big);
        Assert.True(editor.Execute(command).WasDone);
        Assert.NotEmpty(command.MadeRecipes);
        foreach (BorderRecipe recipe in command.MadeRecipes)
        {
            Assert.Equal("smooth-fractured", recipe.StyleName);
        }

        editor.Undo();

        // 200 provinces of 600 km²: softened. Since 0.17.2 they keep the
        // style anyway (the project owner's rule), with the roughness
        // multiplied by the softening (below the plan's 0.5).
        SplitPlan small = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 200 });
        SplitProvinceCommand softened = new SplitProvinceCommand(small);
        Assert.True(editor.Execute(softened).WasDone);
        Assert.NotEmpty(softened.MadeRecipes);
        Assert.Contains(softened.MadeRecipes, recipe => recipe.Roughness < small.Roughness);
    }
}
