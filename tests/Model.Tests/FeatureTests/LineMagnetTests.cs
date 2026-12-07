// LineMagnetTests.cs
//
// WHAT: tests of the line magnet (LineMagnet.cs, subset 1.1) and of
// "Stick to borders" for new rivers (RiverSticking.cs, subset 1.5): a line
// drawn along a target follows all its nodes, also along a long straight
// stroke; a line that only crosses a target is left alone; an end stops
// on the target; two targets meeting at a node are followed through it;
// a closed target is followed the short way round; a styled river keeps
// its stuck part exactly on the border.
//
// WHY: the project owner found that rivers "don't really stick to
// provinces nodes" (December 2026).

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.FeatureTests;

public sealed class LineMagnetTests
{
    [Fact]
    public void A_long_straight_stroke_along_a_zigzag_target_passes_through_every_node()
    {
        IReadOnlyList<Position> target = Shapes.Line(0, 0, 25, 2, 50, 0, 75, 2, 100, 0);
        List<MagnetPosition> pulled = LineMagnet.Pull(Shapes.Line(0, 1, 100, 1), new[] { target }, 3);
        List<Position> line = LineMagnet.PositionsOf(pulled);

        Assert.Equal(target, line);
        Assert.All(pulled, position => Assert.True(position.Stuck));
    }

    [Fact]
    public void A_line_that_only_crosses_a_target_is_left_as_drawn()
    {
        IReadOnlyList<Position> target = Shapes.Line(50, -100, 50, 100);
        List<MagnetPosition> pulled = LineMagnet.Pull(Shapes.Line(0, 0, 100, 0), new[] { target }, 3);

        Assert.Equal(Shapes.Line(0, 0, 100, 0), LineMagnet.PositionsOf(pulled));
        Assert.All(pulled, position => Assert.False(position.Stuck));
    }

    [Fact]
    public void An_end_drawn_near_a_target_lands_on_it_and_near_a_node_on_the_node()
    {
        IReadOnlyList<Position> coast = Shapes.Line(50, -100, 50, 100);
        List<Position> line = LineMagnet.PositionsOf(LineMagnet.Pull(Shapes.Line(0, 10, 48, 10), new[] { coast }, 3));
        Assert.Equal(new Position(0, 10), line[0]);
        Assert.True(SegmentMath.Distance(new Position(50, 10), line[line.Count - 1]) < 1e-9, line[line.Count - 1].ToString());

        // Within a third of the distance from a node: exactly on the node.
        IReadOnlyList<Position> bent = Shapes.Line(50, -100, 50, 10, 60, 100);
        List<Position> toNode = LineMagnet.PositionsOf(LineMagnet.Pull(Shapes.Line(0, 10, 49.5, 10.5), new[] { bent }, 3));
        Assert.Equal(new Position(50, 10), toNode[toNode.Count - 1]);
    }

    [Fact]
    public void Two_targets_meeting_at_a_node_are_followed_through_it()
    {
        IReadOnlyList<Position> first = Shapes.Line(0, 0, 50, 0);
        IReadOnlyList<Position> second = Shapes.Line(50, 0, 50, 50);
        List<Position> line = LineMagnet.PositionsOf(LineMagnet.Pull(Shapes.Line(0, 1, 49, 1, 49, 50), new[] { first, second }, 3));

        Assert.Equal(Shapes.Line(0, 0, 50, 0, 50, 50), line);
    }

    [Fact]
    public void A_line_across_the_mouth_of_a_narrow_inlet_does_not_go_round_it()
    {
        IReadOnlyList<Position> coast = Shapes.Line(0, 0, 50, 0, 50, 40, 53, 40, 53, 0, 100, 0);
        List<Position> line = LineMagnet.PositionsOf(LineMagnet.Pull(Shapes.Line(0, 1, 100, 1), new[] { coast }, 3));

        Assert.DoesNotContain(new Position(50, 40), line);
        Assert.Equal(new Position(0, 0), line[0]);
        Assert.Equal(new Position(100, 0), line[line.Count - 1]);
    }

    [Fact]
    public void A_closed_target_is_followed_the_short_way_round()
    {
        IReadOnlyList<Position> square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);
        List<Position> line = LineMagnet.PositionsOf(LineMagnet.Pull(Shapes.Line(1, 40, 1, 1, 40, 1), new[] { square }, 3));

        Assert.Contains(new Position(0, 0), line);
        Assert.DoesNotContain(new Position(100, 100), line);
        Assert.Equal(new Position(0, 40), line[0]);
        Assert.Equal(new Position(40, 0), line[line.Count - 1]);
    }

    [Fact]
    public void A_styled_river_drawn_along_a_border_keeps_that_part_exactly_on_it()
    {
        ProvinceMap map = new ProvinceMap();
        map.AddLine(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), 0.5);

        // Along the bottom border from x = 10 to 90, then away into the land.
        IReadOnlyList<Position> stroke = Shapes.Line(10, 1, 90, 1, 90, 60);
        List<MagnetPosition> pulled = RiverSticking.Stick(stroke, map, MapFeatures.Empty, 3);
        Assert.True(RiverSticking.AnyStuck(pulled));

        BorderStyleChoice style = new BorderStyleChoice(StyleRegistry.FindNewest("river")!, 0.5, 5);
        River river = RiverSticking.Make("rv-x", "X", pulled, style, RiverEffects.None);
        Assert.Null(river.Recipe);
        Assert.Equal(new Position(10, 0), river.Line[0]);
        Assert.Contains(new Position(90, 0), river.Line);
        Assert.Equal(new Position(90, 60), river.Line[river.Line.Count - 1]);

        // Every position from the start to (90, 0) lies on the border (y = 0).
        int corner = IndexOf(river.Line, new Position(90, 0));
        for (int i = 0; i <= corner; i++)
        {
            Assert.Equal(0, river.Line[i].Y, 9);
        }

        // Nothing near: the river is made as before, with its recipe.
        List<MagnetPosition> free = RiverSticking.Stick(Shapes.Line(20, 30, 80, 40), map, MapFeatures.Empty, 3);
        Assert.False(RiverSticking.AnyStuck(free));
        Assert.NotNull(RiverSticking.Make("rv-y", "Y", free, style, RiverEffects.None).Recipe);
    }

    private static int IndexOf(IReadOnlyList<Position> line, Position wanted)
    {
        for (int i = 0; i < line.Count; i++)
        {
            if (line[i] == wanted)
            {
                return i;
            }
        }

        return -1;
    }
}
