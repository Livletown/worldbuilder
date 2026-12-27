// LabelPlacementTests.cs
//
// WHAT: tests of subset 1.8 (names on the map): the grid and its distances,
// the fitting arithmetic, where a name goes in simple shapes (a long
// rectangle, a tall one, a bent L shape), regions of touching provinces,
// and the removal of overlapping names.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.LabelTests;

public sealed class LabelPlacementTests
{
    private static List<IReadOnlyList<Position>> Ring(params (double X, double Y)[] corners)
    {
        List<Position> ring = new List<Position>();
        foreach ((double x, double y) in corners)
        {
            ring.Add(new Position(x, y));
        }

        ring.Add(ring[0]);
        return new List<IReadOnlyList<Position>> { ring };
    }

    [Fact]
    public void The_grid_knows_inside_cells_and_their_distance_to_the_edge()
    {
        RegionGrid grid = new RegionGrid(Ring((0, 0), (100, 0), (100, 100), (0, 100)), 20);

        Assert.Equal(5, grid.CellSize, 9);
        Assert.False(grid.IsInside(0, 0));
        Assert.True(grid.IsInside(1, 1));

        // The middle cell is about 50 units from the edge, a corner cell 2.5.
        Assert.InRange(grid.DistanceAt(11, 11), 45, 55);
        Assert.InRange(grid.DistanceAt(1, 1), 2, 3);
    }

    [Fact]
    public void A_hole_is_outside()
    {
        List<IReadOnlyList<Position>> lines = Ring((0, 0), (100, 0), (100, 100), (0, 100));
        lines.AddRange(Ring((40, 40), (60, 40), (60, 60), (40, 60)));
        RegionGrid grid = new RegionGrid(lines, 20);

        Assert.False(grid.IsInside(11, 11));
        Assert.True(grid.IsInside(4, 4));
    }

    [Fact]
    public void The_long_direction_of_a_diagonal_cloud_is_diagonal_and_reads_rightwards()
    {
        (double x, double y, double ratio) = LabelMath.LongDirection(10, -9, 10);

        Assert.True(x > 0);
        Assert.Equal(Math.Sqrt(0.5), x, 6);
        Assert.Equal(-Math.Sqrt(0.5), y, 6);
        Assert.True(ratio > 4);
    }

    [Fact]
    public void A_parabola_is_fitted_exactly()
    {
        List<double> us = new List<double> { -2, -1, 0, 1, 2, 3 };
        List<double> vs = new List<double>();
        List<double> weights = new List<double>();
        foreach (double u in us)
        {
            vs.Add(2 + (0.5 * u) + (u * u));
            weights.Add(1);
        }

        double[] curve = LabelMath.FitPolynomial(us, vs, weights, 2);

        Assert.Equal(2, curve[0], 9);
        Assert.Equal(0.5, curve[1], 9);
        Assert.Equal(1, curve[2], 9);
    }

    [Fact]
    public void Points_at_one_place_give_a_level_line_instead_of_nonsense()
    {
        double[] curve = LabelMath.FitPolynomial(new List<double> { 1, 1, 1 }, new List<double> { 4, 6, 5 }, new List<double> { 1, 1, 1 }, 2);

        Assert.Equal(5, curve[0], 9);
        Assert.Equal(0, curve[1]);
        Assert.Equal(0, curve[2]);
    }

    [Fact]
    public void A_long_rectangle_gets_a_level_name_through_its_middle_as_large_as_fits()
    {
        RegionGrid grid = new RegionGrid(Ring((0, 0), (400, 0), (400, 100), (0, 100)), 60);

        LabelPlacement placement = LabelPlacer.Place(grid, 5, LabelShape.Curved)!;

        Position start = placement.Path[0];
        Position end = placement.Path[^1];
        Assert.True(end.X > start.X, "reads left to right");
        Assert.InRange(start.Y, 40, 60);
        Assert.InRange(end.Y, 40, 60);

        // Thickness 50 allows 75; the length (400 / 5 = 80) allows a bit more.
        Assert.InRange(placement.Size, 60, 80);
        Assert.InRange(end.X - start.X, 0.9 * 5 * placement.Size, 1.01 * 5 * placement.Size);
    }

    [Fact]
    public void A_tall_rectangle_gets_a_name_that_reads_upwards()
    {
        RegionGrid grid = new RegionGrid(Ring((0, 0), (60, 0), (60, 500), (0, 500)), 60);

        LabelPlacement placement = LabelPlacer.Place(grid, 6, LabelShape.Curved)!;

        Position start = placement.Path[0];
        Position end = placement.Path[^1];
        Assert.True(end.Y < start.Y, "y grows downwards, so upwards means a smaller y");
        Assert.InRange(start.X, 20, 40);
        Assert.InRange(end.X, 20, 40);
    }

    [Fact]
    public void A_round_region_gets_a_level_name()
    {
        RegionGrid grid = new RegionGrid(Ring((0, 0), (100, 0), (100, 100), (0, 100)), 40);

        LabelPlacement placement = LabelPlacer.Place(grid, 4, LabelShape.Straight)!;

        Assert.Equal(placement.Path[0].Y, placement.Path[^1].Y, 6);
    }

    [Fact]
    public void A_curved_name_bends_no_more_than_allowed()
    {
        // A wide arch: a half ring.
        List<(double, double)> corners = new List<(double, double)>();
        for (int i = 0; i <= 20; i++)
        {
            double angle = Math.PI * i / 20;
            corners.Add((500 + (400 * Math.Cos(angle)), 500 - (400 * Math.Sin(angle))));
        }

        for (int i = 20; i >= 0; i--)
        {
            double angle = Math.PI * i / 20;
            corners.Add((500 + (250 * Math.Cos(angle)), 500 - (250 * Math.Sin(angle))));
        }

        RegionGrid grid = new RegionGrid(Ring(corners.ToArray()), 70);
        LabelPlacement placement = LabelPlacer.Place(grid, 6, LabelShape.Curved)!;

        Position start = placement.Path[0];
        Position end = placement.Path[^1];
        Position middle = placement.Path[placement.Path.Count / 2];
        double chord = Math.Sqrt(((end.X - start.X) * (end.X - start.X)) + ((end.Y - start.Y) * (end.Y - start.Y)));
        double bow = Math.Abs(middle.Y - ((start.Y + end.Y) / 2));
        Assert.True(bow > 0.02 * chord, "an arch gives a curved name");
        Assert.True(bow <= (LabelPlacer.MaxBend * chord * 1.1) + 1e-6, "but not more bent than allowed");
        Assert.True(middle.Y < start.Y, "the name bows upwards like the arch");
    }

    [Fact]
    public void Touching_provinces_with_one_value_make_one_region_with_its_outer_edge()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(300, 0), new(300, 100), new(0, 100), new(0, 0) }, 1));
        editor.Execute(new DrawLineCommand(new List<Position> { new(100, -10), new(100, 110) }, 1));
        editor.Execute(new DrawLineCommand(new List<Position> { new(200, -10), new(200, 110) }, 1));
        Assert.Equal(3, editor.Map.ProvinceCount);
        string left = editor.Map.FindProvinceAt(new Position(50, 50))!;
        string middle = editor.Map.FindProvinceAt(new Position(150, 50))!;
        string right = editor.Map.FindProvinceAt(new Position(250, 50))!;
        Dictionary<string, string> values = new Dictionary<string, string> { [left] = "a", [middle] = "a", [right] = "b" };

        List<MapRegion> regions = RegionFinder.Find(editor.Map, id => values.GetValueOrDefault(id));

        Assert.Equal(2, regions.Count);
        MapRegion a = regions.Find(region => region.Key == "a")!;
        Assert.Equal(2, a.ProvinceIds.Count);

        // The shared border of the two "a" provinces is not an edge.
        string? shared = null;
        foreach (string borderId in a.EdgeBorderIds)
        {
            List<Position> line = editor.Map.FullLine(editor.Map.GetBorder(borderId));
            if (line.TrueForAll(p => Math.Abs(p.X - 100) < 1e-6))
            {
                shared = borderId;
            }
        }

        Assert.Null(shared);
    }

    [Fact]
    public void The_labeller_names_each_region_once()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(600, 0), new(600, 100), new(0, 100), new(0, 0) }, 1));
        editor.Execute(new DrawLineCommand(new List<Position> { new(300, -10), new(300, 110) }, 1));
        string left = editor.Map.FindProvinceAt(new Position(50, 50))!;

        List<PlacedLabel> labels = MapLabeller.Label(editor.Map, id => id == left ? "west" : "east", key => key.ToUpperInvariant(),
            borderId => editor.Map.FullLine(editor.Map.GetBorder(borderId)), (key, text) => text.Length * 0.8, LabelShape.Curved);

        Assert.Equal(2, labels.Count);
        PlacedLabel west = labels.Find(label => label.Key == "west")!;
        Assert.Equal("WEST", west.Text);
        Assert.True(west.Placement.Path[^1].X <= 300);
    }

    [Fact]
    public void The_size_factor_is_applied_before_overlaps_are_checked()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(600, 0), new(600, 100), new(0, 100), new(0, 0) }, 1));
        editor.Execute(new DrawLineCommand(new List<Position> { new(300, -10), new(300, 110) }, 1));
        string left = editor.Map.FindProvinceAt(new Position(50, 50))!;

        List<PlacedLabel> normal = MapLabeller.Label(editor.Map, id => id == left ? "west" : "east", key => key,
            borderId => editor.Map.FullLine(editor.Map.GetBorder(borderId)), (key, text) => text.Length * 0.8, LabelShape.Curved);
        List<PlacedLabel> doubled = MapLabeller.Label(editor.Map, id => id == left ? "west" : "east", key => key,
            borderId => editor.Map.FullLine(editor.Map.GetBorder(borderId)), (key, text) => text.Length * 0.8, LabelShape.Curved, 2);

        Assert.Equal(2, normal.Count);
        Assert.Equal(2 * normal[0].Placement.Size, doubled[0].Placement.Size, 9);
        Assert.True(doubled.Count <= normal.Count);
    }

    [Fact]
    public void A_smaller_name_over_a_larger_one_is_dropped()
    {
        LabelPlacement big = new LabelPlacement(new List<Position> { new(0, 0), new(500, 0) }, 100);
        LabelPlacement small = new LabelPlacement(new List<Position> { new(200, 10), new(260, 10) }, 20);
        LabelPlacement away = new LabelPlacement(new List<Position> { new(0, 300), new(60, 300) }, 20);

        List<PlacedLabel> kept = LabelSpacing.KeepClear(new List<PlacedLabel>
        {
            new PlacedLabel("s", "S", small), new PlacedLabel("b", "B", big), new PlacedLabel("a", "A", away),
        });

        Assert.Equal(new[] { "b", "a" }, kept.ConvertAll(label => label.Key));
    }

    [Fact]
    public void A_look_is_brought_within_its_ranges()
    {
        MapLook wild = MapLook.Default with { SizeFactor = 9, OutlineWidth = -1, FontFamily = " ", TextOpacity = double.NaN };

        MapLook safe = wild.Checked();

        Assert.Equal(2, safe.SizeFactor);
        Assert.Equal(0, safe.OutlineWidth);
        Assert.Equal("Georgia", safe.FontFamily);
        Assert.Equal(MapLook.Default.TextOpacity, safe.TextOpacity);
    }

    [Fact]
    public void Names_are_hidden_in_the_modes_listed_and_when_switched_off()
    {
        MapLook look = MapLook.Default with { ShowNames = true, HiddenModes = new List<string> { "religion" } };

        Assert.True(look.ShowsNamesIn(MapLook.ModeKey("culture", null)));
        Assert.False(look.ShowsNamesIn(MapLook.ModeKey("religion", null)));
        Assert.True(look.ShowsNamesIn(MapLook.ModeKey("religion", "level-1")));
        Assert.False((look with { ShowNames = false }).ShowsNamesIn("culture"));
        Assert.True(look.SameAs(look with { HiddenModes = new List<string> { "religion" } }));
        Assert.False(look.SameAs(look with { HiddenModes = new List<string>() }));

        // The order of map modes (format 1.21) is compared one key at a time too.
        MapLook ordered = look with { ModeOrder = new List<string> { "religion", "provinces" } };
        Assert.True(ordered.SameAs(look with { ModeOrder = new List<string> { "religion", "provinces" } }));
        Assert.False(ordered.SameAs(look with { ModeOrder = new List<string> { "provinces", "religion" } }));
        Assert.False(ordered.SameAs(look));
    }
}
