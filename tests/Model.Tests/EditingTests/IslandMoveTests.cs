// IslandMoveTests.cs
//
// WHAT: tests of moving, turning and resizing a selection that holds
// islands (fix after 0.41.0, the project owner's report "moving several
// provinces including islands does often not work; same for rotating"):
//   - a province with a hole (a lake or a sea with an island in it) can
//     be moved and turned, with or without its island;
//   - a moved archipelago keeps its shapes with "fit to neighbours" on:
//     its islands are not fitted onto each other, and the straits between
//     them stay sea;
//   - "fit in place" still closes the gaps between selected provinces;
//   - resizing islands with "regenerate styles" never crashes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class IslandMoveTests
{
    private const double Snap = 2;

    [Fact]
    public void A_lake_province_and_its_island_move_and_turn_together()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(40, 40, 60, 40, 60, 60, 40, 60, 40, 40), Snap));
        string lake = editor.Map.FindProvinceAt(new Position(10, 10))!;
        string island = editor.Map.FindProvinceAt(new Position(50, 50))!;
        string start = MapFingerprint.Of(editor.Map);

        ShapeTransform turn = new ShapeTransform(new Position(300, 0), new Position(50, 50), 1, 30);
        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { lake, island }, turn, 3, Snap,
            BorderRestyler.For(editor), false));

        Assert.True(result.WasDone, result.RefusalReason);
        ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(Snap), false);
        Assert.Equal(island, editor.Map.FindProvinceAt(new Position(350, 50)));
        Assert.Equal(lake, editor.Map.FindProvinceAt(turn.Apply(new Position(10, 10))));
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Equal(2, editor.Map.GetProvince(lake).Rings.Count);
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 50)));

        editor.Undo();
        Assert.Equal(start, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_lake_with_an_empty_hole_keeps_the_hole_empty()
    {
        // A hole with nothing in it (a lake drawn, then its island deleted).
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(40, 40, 60, 40, 60, 60, 40, 60, 40, 40), Snap));
        string island = editor.Map.FindProvinceAt(new Position(50, 50))!;
        editor.Execute(new DeleteProvincesCommand(new[] { island }));
        string land = editor.Map.FindProvinceAt(new Position(10, 10))!;

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { land }, ShapeTransform.Move(new Position(0, 250)),
            0, Snap));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(land, editor.Map.FindProvinceAt(new Position(10, 260)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 300)));
        Assert.Equal(2, editor.Map.GetProvince(land).Rings.Count);
    }

    [Theory]
    [InlineData(3, 12.0)]
    [InlineData(9, 12.0)]
    [InlineData(6, 30.0)]
    [InlineData(10, 30.0)]
    public void An_archipelago_moved_or_turned_with_fitting_keeps_its_shapes(int seed, double fit)
    {
        // Seen before the fix: islands pulled onto each other (one fell
        // from 486 to 1 square unit), straits filled with land, or the
        // move refused as "could not be placed cleanly".
        MapEditor editor = new MapEditor();
        IslandSettings settings = new IslandSettings { Radius = 120, IslandCount = 4, Provinces = 6, Seed = seed };
        AddIslandsCommand add = new AddIslandsCommand(IslandPlanner.Plan(editor.Map, new Position(300, 300), settings, Snap));
        Assert.True(editor.Execute(add).WasDone);
        List<string> group = new List<string>(add.MadeProvinceIds);
        Dictionary<string, double> areas = Areas(editor.Map, group);

        foreach (ShapeTransform transform in new[]
        {
            ShapeTransform.Move(new Position(700.3, 40.7)),
            new ShapeTransform(new Position(700, 0), new Position(300, 300), 1, 33),
        })
        {
            CommandResult result = editor.Execute(new TransformProvincesCommand(group, transform, fit, Snap,
                BorderRestyler.For(editor), false));

            Assert.True(result.WasDone, result.RefusalReason);
            ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(Snap), false);
            Dictionary<string, double> after = Areas(editor.Map, group);
            foreach (string id in group)
            {
                Assert.True(Math.Abs(after[id] - areas[id]) <= 0.01 * areas[id],
                    $"{id}: area {areas[id]:F1} became {after[id]:F1}");
            }

            editor.Undo();
        }
    }

    [Fact]
    public void Neighbours_moved_together_against_a_province_stay_joined_without_slivers()
    {
        // Both outlines are fitted before either is drawn, so their shared
        // border must be fitted the same way in both (no empty sliver).
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 50, 0, 50, 50, 0, 50, 0, 0), Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(260, 0, 290, 0, 290, 50, 260, 50, 260, 0), Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(250, 25, 300, 25), Snap));
        string a = editor.Map.FindProvinceAt(new Position(275, 10))!;
        string b = editor.Map.FindProvinceAt(new Position(275, 40))!;

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { a, b },
            ShapeTransform.Move(new Position(-208.5, 0.3)), 3, Snap, BorderRestyler.For(editor), false));

        Assert.True(result.WasDone, result.RefusalReason);
        ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(Snap), false);
        for (double x = 50.2; x < 81; x += 0.5)
        {
            Assert.Equal(a, editor.Map.FindProvinceAt(new Position(x, 25.3 - 0.02)));
            Assert.Equal(b, editor.Map.FindProvinceAt(new Position(x, 25.3 + 0.02)));
        }
    }

    [Fact]
    public void Fitting_in_place_still_closes_the_gaps_between_selected_provinces()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), 0.25));
        editor.Execute(new DrawLineCommand(Shapes.Line(11, 0, 21, 0, 21, 10, 11, 10, 11, 0), 0.25));
        List<string> both = new List<string>();
        foreach (Province province in editor.Map.Provinces)
        {
            both.Add(province.Id);
        }

        CommandResult result = editor.Execute(new TransformProvincesCommand(both, ShapeTransform.Move(new Position(0, 0)), 2, 0.25));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(10.5, 5)));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(13)]
    [InlineData(20)]
    public void Resizing_islands_with_regenerated_styles_never_crashes(int seed)
    {
        // Seen before the fix: generating a small island's coast again at a
        // smaller size gave two straight lines between the same two
        // junctions (a ring with no area), and the command threw.
        MapEditor editor = new MapEditor();
        IslandSettings settings = new IslandSettings { Radius = 120, IslandCount = 4, Provinces = 6, Seed = seed };
        AddIslandsCommand add = new AddIslandsCommand(IslandPlanner.Plan(editor.Map, new Position(300, 300), settings, Snap));
        Assert.True(editor.Execute(add).WasDone);
        List<string> group = new List<string>(add.MadeProvinceIds);

        foreach (double scale in new[] { 0.35, 0.5, 0.65, 1.4 })
        {
            ShapeTransform transform = new ShapeTransform(new Position(600, 0), new Position(300, 300), scale, 72);
            CommandResult result = editor.Execute(new TransformProvincesCommand(group, transform, 0, Snap,
                BorderRestyler.For(editor), true));
            if (result.WasDone)
            {
                ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(Snap), false);
                editor.Undo();
            }
        }
    }

    private static Dictionary<string, double> Areas(ProvinceMap map, List<string> ids)
    {
        Dictionary<string, double> areas = new Dictionary<string, double>();
        foreach (string id in ids)
        {
            double twice = 0;
            foreach (IReadOnlyList<Position> outline in map.OutlinesOf(id))
            {
                twice += PolygonMath.TwiceSignedArea(outline);
            }

            areas[id] = Math.Abs(twice) / 2;
        }

        return areas;
    }
}
