// LabelLinesTests.cs
//
// WHAT: tests of names of several lines (0.50.0): one line is untouched;
// two lines are one above the other in reading order, centred on the place
// found and as high as HeightRatio says; a block fits in its region and is
// not made smaller where only the width counts; also along a
// slanted path; the width is that of the widest line.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Xunit;

namespace Worldbuilder.Model.Tests.LabelTests;

public sealed class LabelLinesTests
{
    private static PlacedLabel Placed(string text, params Position[] path)
    {
        return new PlacedLabel("k", text, new LabelPlacement(path, 90));
    }

    [Fact]
    public void One_line_comes_back_as_it_is()
    {
        PlacedLabel label = Placed("Burgundy", new Position(0, 0), new Position(100, 0));
        Assert.Same(label, Assert.Single(LabelLines.Split(label)));
    }

    [Fact]
    public void Two_lines_are_stacked_as_high_as_the_ratio_says()
    {
        List<PlacedLabel> lines = LabelLines.Split(Placed("Burgundy\nMonarchy", new Position(0, 50), new Position(50, 50), new Position(100, 50)));

        Assert.Equal(new[] { "Burgundy", "Monarchy" }, new[] { lines[0].Text, lines[1].Text });
        Assert.All(lines, line => Assert.Equal("k", line.Key));
        Assert.Equal(90, lines[0].Placement.Size);
        Assert.Equal(lines[0].Placement.Size * LabelLines.LowerLineSize, lines[1].Placement.Size, 9);
        double upper = lines[0].Placement.Path[1].Y;
        double lower = lines[1].Placement.Path[1].Y;
        Assert.True(upper < 50 && lower > 50, "the name above, its value under it (y grows downwards)");
        double height = lower + (lines[1].Placement.Size / 2) - (upper - (lines[0].Placement.Size / 2));
        Assert.True(height <= 90 * LabelLines.HeightRatio("a\nb") * 2 / LabelPlacer.SizePerThickness, "height " + height);
    }

    [Fact]
    public void A_block_is_smaller_only_where_the_height_counts()
    {
        Position[] square = { new(0, 0), new(100, 0), new(100, 100), new(0, 100), new(0, 0) };
        RegionGrid grid = new RegionGrid(new List<IReadOnlyList<Position>> { square }, 30);
        double ratio = LabelLines.HeightRatio("a\nb\nc");

        // A long name: the width decides, so three lines are nearly as large as one
        // (they keep a little further from the thin ends), not half as large.
        double oneLine = LabelPlacer.Place(grid, 40, LabelShape.Level)!.Size;
        Assert.InRange(LabelPlacer.Place(grid, 40, LabelShape.Level, ratio)!.Size, 0.8 * oneLine, oneLine);

        // A short one: the height decides, and three lines stay inside the square.
        double size = LabelPlacer.Place(grid, 0.5, LabelShape.Level, ratio)!.Size;
        Assert.True(size < LabelPlacer.Place(grid, 0.5, LabelShape.Level)!.Size);
        Assert.True(size * 1.1 * (1 + (2 * LabelLines.LowerLineSize)) <= 105, "size " + size);
    }

    [Fact]
    public void Names_that_overlap_only_by_their_lower_line_are_not_both_kept()
    {
        PlacedLabel upper = Placed("A\nB", new Position(0, 0), new Position(100, 0));
        PlacedLabel under = new PlacedLabel("k2", "C", new LabelPlacement(new[] { new Position(0, 100), new Position(100, 100) }, 80));
        Assert.Equal(2, LabelSpacing.KeepClear(new[] { upper with { Text = "A" }, under }).Count);
        Assert.Equal("A\nB", Assert.Single(LabelSpacing.KeepClear(new[] { upper, under })).Text);
    }

    [Fact]
    public void Lines_on_a_path_going_up_are_beside_each_other()
    {
        // Read upwards (x constant, y falling), "under" is to the right.
        List<PlacedLabel> lines = LabelLines.Split(Placed("A\nB", new Position(0, 100), new Position(0, 0)));
        Assert.True(lines[0].Placement.Path[0].X < 0);
        Assert.True(lines[1].Placement.Path[0].X > 0);
    }

    [Fact]
    public void The_width_is_the_widest_lines()
    {
        Assert.Equal(8, LabelLines.WidthPerSize("Burgundy\nRich", line => line.Length));
        Assert.Equal(12 * LabelLines.LowerLineSize, LabelLines.WidthPerSize("Bar\nConstitution", line => line.Length));
    }

    [Fact]
    public void A_lower_line_in_brackets_is_written_smaller()
    {
        // The overlord under a vassal's name, then an attribute as usual.
        List<PlacedLabel> lines = LabelLines.Split(Placed("Burgundy\n(France)\nMonarchy", new Position(0, 50), new Position(100, 50)));
        Assert.Equal(90 * LabelLines.BracketLineSize, lines[1].Placement.Size, 9);
        Assert.Equal(90 * LabelLines.LowerLineSize, lines[2].Placement.Size, 9);
        Assert.Equal(16 * LabelLines.BracketLineSize, LabelLines.WidthPerSize("Burgundy\n(Holy Roman Emp)", line => line.Length), 9);
        Assert.True(LabelLines.HeightRatio("a\n(b)") < LabelLines.HeightRatio("a\nb"));

        // Alone or first, a name in brackets keeps its full size.
        Assert.Equal(3, LabelLines.WidthPerSize("(a)", line => line.Length));
    }
}
