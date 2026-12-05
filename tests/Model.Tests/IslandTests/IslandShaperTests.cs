// IslandShaperTests.cs
//
// WHAT: tests of the island outline maker and of the planner (step 13):
// a closed ring, clockwise, never crossing itself, repeatable, the right
// size; groups whose islands never touch; islands that would cut existing
// land left out; provinces shared out by area.
//
// WHY: these are the promises the command and the window rely on (an
// outline that crosses itself would be refused by the map).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.IslandTests;

public sealed class IslandShaperTests
{
    [Theory]
    [InlineData(0.0, 0.0, 0.0)]
    [InlineData(1.0, 0.0, 0.0)]
    [InlineData(1.0, 1.0, 45.0)]
    [InlineData(0.6, 0.5, 170.0)]
    public void An_outline_is_closed_clockwise_and_never_crosses_itself(double irregularity, double elongation, double direction)
    {
        IslandSettings settings = new IslandSettings { Irregularity = irregularity, Elongation = elongation, Direction = direction };
        for (int seed = 1; seed <= 30; seed++)
        {
            List<Position> outline = IslandShaper.Make(new Position(500, 400), 100, settings, new SeededRandom(seed, 40));

            Assert.Equal(IslandShaper.Points + 1, outline.Count);
            Assert.Equal(outline[0], outline[outline.Count - 1]);
            Assert.True(PolygonMath.TwiceSignedArea(outline) > 0, "clockwise on screen");
            Assert.Empty(CrossingFinder.FindSelfCrossings(outline, 0));
        }
    }

    [Fact]
    public void A_smooth_round_island_is_a_circle_of_the_asked_radius()
    {
        IslandSettings settings = new IslandSettings { Irregularity = 0, Elongation = 0 };
        List<Position> outline = IslandShaper.Make(new Position(10, 20), 50, settings, new SeededRandom(1, 40));

        foreach (Position point in outline)
        {
            Assert.Equal(50, SegmentMath.Distance(new Position(10, 20), point), 6);
        }
    }

    [Fact]
    public void The_same_settings_give_the_same_outline()
    {
        IslandSettings settings = new IslandSettings { Irregularity = 0.8, Elongation = 0.3, Direction = 30 };
        List<Position> first = IslandShaper.Make(new Position(0, 0), 80, settings, new SeededRandom(7, 40));
        List<Position> second = IslandShaper.Make(new Position(0, 0), 80, settings, new SeededRandom(7, 40));
        List<Position> other = IslandShaper.Make(new Position(0, 0), 80, settings, new SeededRandom(8, 40));

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void A_group_of_islands_never_touch_each_other()
    {
        IslandSettings settings = new IslandSettings { IslandCount = 12, Seed = 4 };
        IslandPlan plan = IslandPlanner.Plan(new ProvinceMap(), new Position(1000, 1000), settings, 2);

        Assert.Equal(12, plan.Outlines.Count + plan.LeftOut);
        Assert.True(plan.Outlines.Count >= 8, "most islands find a place");
        for (int i = 0; i < plan.Outlines.Count; i++)
        {
            for (int j = i + 1; j < plan.Outlines.Count; j++)
            {
                Assert.False(Cross(plan.Outlines[i], plan.Outlines[j]));
            }
        }
    }

    [Fact]
    public void An_island_over_existing_land_is_left_out()
    {
        MapEditor editor = new MapEditor();
        // A square province from (0,0) to (400,300).
        editor.Execute(new DrawLineCommand(new List<Position> { new(0, 0), new(400, 0), new(400, 300), new(0, 300), new(0, 0) }, 2));

        IslandPlan across = IslandPlanner.Plan(editor.Map, new Position(400, 150), new IslandSettings(), 2);
        IslandPlan covering = IslandPlanner.Plan(editor.Map, new Position(200, 150), new IslandSettings { Radius = 600, Irregularity = 0 }, 2);
        IslandPlan inside = IslandPlanner.Plan(editor.Map, new Position(200, 150), new IslandSettings { Radius = 40 }, 2);
        IslandPlan sea = IslandPlanner.Plan(editor.Map, new Position(1000, 150), new IslandSettings(), 2);

        Assert.Empty(across.Outlines);
        Assert.Equal(1, across.LeftOut);
        Assert.Empty(covering.Outlines);
        Assert.Single(inside.Outlines);
        Assert.Single(sea.Outlines);
    }

    [Fact]
    public void Provinces_are_shared_out_by_area_with_at_least_one_each()
    {
        List<IReadOnlyList<Position>> islands = new List<IReadOnlyList<Position>>
        {
            Square(0, 0, 30),  // area 900
            Square(100, 0, 10),  // area 100
        };

        Assert.Equal(new List<int> { 9, 1 }, IslandPlanner.ShareProvinces(islands, 10));
        Assert.Equal(new List<int> { 1, 1 }, IslandPlanner.ShareProvinces(islands, 1));
        Assert.Equal(new List<int> { 18, 2 }, IslandPlanner.ShareProvinces(islands, 20));
    }

    [Fact]
    public void Settings_out_of_range_are_refused_in_plain_words()
    {
        Assert.Throws<ArgumentException>(() => new IslandSettings { Radius = 0 }.Check());
        Assert.Throws<ArgumentException>(() => new IslandSettings { Irregularity = 1.5 }.Check());
        Assert.Throws<ArgumentException>(() => new IslandSettings { Direction = double.NaN }.Check());
        Assert.Throws<ArgumentException>(() => new IslandSettings { IslandCount = 0 }.Check());
        Assert.Throws<ArgumentException>(() => new IslandSettings { Provinces = IslandSettings.MaximumProvinces + 1 }.Check());
    }

    private static bool Cross(IReadOnlyList<Position> first, IReadOnlyList<Position> second)
    {
        for (int i = 0; i + 1 < first.Count; i++)
        {
            for (int j = 0; j + 1 < second.Count; j++)
            {
                if (SegmentMath.TryCrossing(first[i], first[i + 1], second[j], second[j + 1], out SegmentCrossing _))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static List<Position> Square(double x, double y, double side)
    {
        return new List<Position> { new(x, y), new(x + side, y), new(x + side, y + side), new(x, y + side), new(x, y) };
    }
}
