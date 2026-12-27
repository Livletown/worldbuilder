// MergeTinyProvincesTests.cs
//
// WHAT: tests of "Merge tiny provinces" (0.81.0): which provinces are found,
// which neighbour each one joins (the same side of a river first), chains of
// tiny provinces, islands, and undo.
//
// WHY: the command changes many provinces at once, so what it leaves must be
// right without looking at each one.

using System.Collections.Generic;
using System.Diagnostics;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.FeatureTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class MergeTinyProvincesTests
{
    private const double Snap = 0.1;

    // A square of land, 100 wide, cut by the given lines.
    private static MapEditor Land(params Position[][] cuts)
    {
        MapEditor editor = RiverShapingTests.Island();
        foreach (Position[] cut in cuts)
        {
            CommandResult result = editor.Execute(new DrawLineCommand(cut, Snap));
            Assert.True(result.WasDone, result.RefusalReason);
        }

        return editor;
    }

    private static MergeTinyProvincesCommand MergeAll(MapEditor editor, double percent)
    {
        MergeTinyProvincesCommand command = new MergeTinyProvincesCommand(TinyProvinces.Find(editor.Map, percent));
        CommandResult result = editor.Execute(command);
        Assert.True(result.WasDone, result.RefusalReason);
        ProvinceChecks.AssertConsistent(editor.Map, Snap, true);
        Assert.Empty(editor.Map.FindLoneBorderIds());
        return command;
    }

    [Fact]
    public void Only_provinces_far_below_the_middle_size_are_found_smallest_first()
    {
        // Widths 1, 2, 27, 30 and 40.
        MapEditor editor = Land(Shapes.Line(1, 0, 1, 100), Shapes.Line(3, 0, 3, 100), Shapes.Line(30, 0, 30, 100), Shapes.Line(60, 0, 60, 100));

        // The first, 1 % of the land, does not count for the typical size: 2, 27, 30, 40 are left.
        Assert.Equal(3000, TinyProvinces.TypicalArea(editor.Map), 6);
        List<string> expected = new List<string> { ProvinceChecks.At(editor.Map, 0.5, 50).Id, ProvinceChecks.At(editor.Map, 2, 50).Id };
        Assert.Equal(expected, TinyProvinces.Find(editor.Map, 10));
        Assert.Empty(TinyProvinces.Find(editor.Map, 1));
        Assert.Empty(TinyProvinces.Find(new ProvinceMap(), 10));
    }

    [Fact]
    public void Slivers_are_found_even_when_they_outnumber_the_real_provinces()
    {
        // Two halves, and three slivers between them.
        MapEditor editor = Land(Shapes.Line(50, 0, 50, 100), Shapes.Line(50.4, 0, 50.4, 100), Shapes.Line(50.8, 0, 50.8, 100), Shapes.Line(51.2, 0, 51.2, 100));

        Assert.Equal(3, TinyProvinces.Find(editor.Map, 2).Count);
    }

    [Fact]
    public void A_sliver_between_a_border_and_a_river_joins_the_land_on_its_side_of_the_river()
    {
        // The river cuts the land 2 to the right of an older border at 50. The
        // sliver touches both halves with the same length: the older border must go.
        foreach (double riverX in new[] { 52.0, 48.0 })
        {
            MapEditor editor = Land(Shapes.Line(50, 0, 50, 100));
            River river = RiverShapingTests.NewRiver(Shapes.Line(riverX, -10, riverX, 110), new RiverEffects(false, true, false, 10));
            Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
            Assert.Equal(3, editor.Map.ProvinceCount);

            MergeTinyProvincesCommand command = MergeAll(editor, 5);

            Assert.Equal((1, 0), (command.MergedCount, command.AloneCount));
            Assert.Equal(2, editor.Map.ProvinceCount);
            Assert.NotEqual(ProvinceChecks.At(editor.Map, riverX - 0.5, 50).Id, ProvinceChecks.At(editor.Map, riverX + 0.5, 50).Id);
            Assert.Equal(riverX * 100, ProvinceChecks.Area(editor.Map, ProvinceChecks.At(editor.Map, 10, 50).Id), 6);
        }
    }

    [Fact]
    public void A_corner_cut_off_by_a_river_joins_across_it_when_there_is_nothing_else()
    {
        MapEditor editor = Land(Shapes.Line(50, 0, 50, 100));
        string right = ProvinceChecks.At(editor.Map, 80, 80).Id;
        River river = RiverShapingTests.NewRiver(Shapes.Line(90, -5, 105, 10), new RiverEffects(false, true, false, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        Assert.Equal(3, editor.Map.ProvinceCount);

        MergeAll(editor, 5);

        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(right, ProvinceChecks.At(editor.Map, 99, 1).Id);
        Assert.Single(editor.Features.Rivers);  // the river itself stays
    }

    [Fact]
    public void Tiny_provinces_beside_each_other_all_disappear_and_the_large_ones_keep_name_and_values()
    {
        // A strip 2 wide between two halves, itself cut in four pieces; the
        // two in the middle also touch each other.
        MapEditor editor = Land(Shapes.Line(49, 0, 49, 100), Shapes.Line(51, 0, 51, 100),
            Shapes.Line(49, 25, 51, 25), Shapes.Line(49, 50, 51, 50), Shapes.Line(49, 75, 51, 75));
        string left = ProvinceChecks.At(editor.Map, 10, 50).Id;
        string right = ProvinceChecks.At(editor.Map, 90, 50).Id;
        string sliver = ProvinceChecks.At(editor.Map, 50, 10).Id;
        Assert.True(editor.Execute(new RenameProvinceCommand(left, "Left")).WasDone);
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-t", "Note"))).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-t", new[] { left }, AttributeValue.FromText("kept"), editor.Features)).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-t", new[] { sliver }, AttributeValue.FromText("gone"), editor.Features)).WasDone);
        string before = MapFingerprint.Of(editor.Map);

        MergeTinyProvincesCommand command = new MergeTinyProvincesCommand(new[] { sliver,
            ProvinceChecks.At(editor.Map, 50, 40).Id, ProvinceChecks.At(editor.Map, 50, 60).Id, ProvinceChecks.At(editor.Map, 50, 90).Id });
        Assert.True(editor.Execute(command).WasDone);

        ProvinceChecks.AssertConsistent(editor.Map, Snap, true);
        Assert.Equal(4, command.MergedCount);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal("Left", editor.Map.GetProvince(left).Name);
        Assert.True(editor.Map.HasProvince(right));
        Assert.Equal("kept", editor.Attributes.ValueOf("at-t", left)!.Text);

        editor.Undo();  // one step for all four
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
        Assert.Equal("gone", editor.Attributes.ValueOf("at-t", sliver)!.Text);
    }

    [Fact]
    public void A_tiny_province_the_user_keeps_wins_over_a_larger_one_merged_into_it()
    {
        // Strips 1.8 and 1 wide beside each other; only the wider one is merged.
        MapEditor editor = Land(Shapes.Line(1.8, 0, 1.8, 100), Shapes.Line(2.8, 0, 2.8, 100));
        string merged = ProvinceChecks.At(editor.Map, 1, 50).Id;
        string kept = ProvinceChecks.At(editor.Map, 2, 50).Id;

        Assert.True(editor.Execute(new MergeTinyProvincesCommand(new[] { merged })).WasDone);

        Assert.False(editor.Map.HasProvince(merged));
        Assert.Equal(280, editor.Map.AreaOf(kept), 6);
    }

    [Fact]
    public void An_island_of_hundreds_of_tiny_provinces_is_joined_quickly()
    {
        // 400 cells. The time limit is generous: the first version, which looked
        // at every border again at each join, took about 4 seconds here.
        ProvinceMap map = new ProvinceMap();
        map.AddLine(Shapes.Line(0, 0, 20, 0, 20, 20, 0, 20, 0, 0), 0.01);
        for (int i = 1; i < 20; i++)
        {
            map.AddLine(Shapes.Line(i, 0, i, 20), 0.01);
            map.AddLine(Shapes.Line(0, i, 20, i), 0.01);
        }

        List<string> all = new List<string>();
        foreach (Province province in map.Provinces)
        {
            all.Add(province.Id);
        }

        Assert.Equal(400, all.Count);
        MapEditor editor = new MapEditor(map);
        Stopwatch watch = Stopwatch.StartNew();
        MergeTinyProvincesCommand command = new MergeTinyProvincesCommand(all);
        Assert.True(editor.Execute(command).WasDone);
        Assert.True(watch.Elapsed.TotalSeconds < 2, "took " + watch.Elapsed.TotalSeconds + " s");
        Assert.Equal(399, command.MergedCount);
        Assert.Equal(400, editor.Map.AreaOf(editor.Map.Provinces[0].Id), 6);
    }

    [Fact]
    public void Islands_stay_and_an_island_of_tiny_provinces_becomes_one()
    {
        MapEditor editor = Land(Shapes.Line(50, 0, 50, 100), Shapes.Line(0, 50, 100, 50),
            Shapes.Line(200, 0, 201, 0, 201, 1, 200, 1, 200, 0),
            Shapes.Line(300, 0, 302, 0, 302, 1, 300, 1, 300, 0), Shapes.Line(301, 0, 301, 1));
        string alone = ProvinceChecks.At(editor.Map, 200.5, 0.5).Id;
        Assert.Equal(7, editor.Map.ProvinceCount);

        MergeTinyProvincesCommand command = MergeAll(editor, 5);

        Assert.Equal((1, 1), (command.MergedCount, command.AloneCount));
        Assert.True(editor.Map.HasProvince(alone));
        Assert.Equal(2, ProvinceChecks.Area(editor.Map, ProvinceChecks.At(editor.Map, 300.5, 0.5).Id), 6);

        // What is left cannot be merged: refused, nothing recorded.
        CommandResult again = editor.Execute(new MergeTinyProvincesCommand(TinyProvinces.Find(editor.Map, 5)));
        Assert.False(again.WasDone);
        Assert.Equal("None of these provinces touches another one.", again.RefusalReason);
        Assert.False(editor.Execute(new MergeTinyProvincesCommand(new[] { "pv-gone" })).WasDone);
    }

    [Fact]
    public void A_tiny_province_inside_a_large_one_leaves_no_line()
    {
        MapEditor editor = Land(Shapes.Line(50, 0, 50, 100), Shapes.Line(20, 20, 22, 20, 22, 22, 20, 22, 20, 20));
        Assert.Equal(3, editor.Map.ProvinceCount);

        MergeAll(editor, 5);

        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(5000, editor.Map.AreaOf(ProvinceChecks.At(editor.Map, 21, 21).Id), 6);
        Assert.Single(editor.Map.GetProvince(ProvinceChecks.At(editor.Map, 21, 21).Id).Rings);
    }
}
