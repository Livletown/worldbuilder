// ReshapeBordersTests.cs
//
// WHAT: tests of step 10e's "reshape borders" (ProvinceMap.ReshapeBorders),
// the heart of the Edit shape tool: junctions move, borders get new
// lines, every ID stays, a shared border changes both its provinces, and
// anything that would cross a border or change which land belongs to
// which province is refused with the map unchanged.
//
// WHY: the tool can move hundreds of nodes at once; the map must stay
// clean whatever the user drags.

using System.Collections.Generic;
using System.Linq;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ReshapeBordersTests
{
    private const double Touch = 0.01;

    // Two 10 x 10 squares side by side; they share the border along x = 10.
    private static ProvinceMap TwoSquares()
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 20, 0, 20, 10, 0, 10, 0, 0);
        Draw(map, 10, 0, 10, 10);
        return map;
    }

    private static string PointNear(ProvinceMap map, double x, double y)
    {
        return map.Points.Single(p => SegmentMath.Distance(p.Position, new Position(x, y)) < 1e-9).Id;
    }

    // The straight border whose two ends are at these places. (The outer
    // rectangle's two halves also join these two junctions, but go round.)
    private static string BorderBetween(ProvinceMap map, double x1, double y1, double x2, double y2)
    {
        string a = PointNear(map, x1, y1);
        string b = PointNear(map, x2, y2);
        return map.Borders.Single(border => border.InnerLine.Count == 0 && ((border.StartPointId == a && border.EndPointId == b)
            || (border.StartPointId == b && border.EndPointId == a))).Id;
    }

    [Fact]
    public void A_moved_junction_reshapes_both_provinces_and_keeps_every_ID()
    {
        ProvinceMap map = TwoSquares();
        string left = At(map, 5, 5).Id;
        string right = At(map, 15, 5).Id;
        List<string> bordersBefore = map.Borders.Select(b => b.Id).ToList();

        BorderReshape reshape = new BorderReshape();
        reshape.MovePoint(PointNear(map, 10, 0), new Position(12, 0));
        ProvinceChanges changes = map.ReshapeBorders(reshape, Touch);

        Assert.False(changes.WasRefused, changes.RefusalReason);
        AssertConsistent(map, Touch, true);
        Assert.Equal(110, Area(map, left), 6);   // (0,0) (12,0) (10,10) (0,10)
        Assert.Equal(90, Area(map, right), 6);
        Assert.Equal(bordersBefore, map.Borders.Select(b => b.Id).ToList());
        Assert.Equal(new[] { left, right }.OrderBy(id => id, System.StringComparer.Ordinal), changes.ChangedProvinceIds);
    }

    [Fact]
    public void A_node_added_to_a_shared_border_changes_both_neighbours()
    {
        ProvinceMap map = TwoSquares();
        string left = At(map, 5, 5).Id;
        string right = At(map, 15, 5).Id;
        string middle = BorderBetween(map, 10, 0, 10, 10);

        BorderReshape reshape = new BorderReshape();
        reshape.SetInnerLine(middle, new[] { new Position(13, 5) });
        Assert.False(map.ReshapeBorders(reshape, Touch).WasRefused);

        AssertConsistent(map, Touch, true);
        Assert.Equal(115, Area(map, left), 6);  // plus the triangle (10,0) (13,5) (10,10)
        Assert.Equal(85, Area(map, right), 6);
        Assert.Equal(left, At(map, 12, 5).Id);
    }

    [Fact]
    public void A_node_dragged_across_another_border_is_refused_and_nothing_changes()
    {
        ProvinceMap map = TwoSquares();
        string left = At(map, 5, 5).Id;
        string middle = BorderBetween(map, 10, 0, 10, 10);

        BorderReshape reshape = new BorderReshape();
        reshape.SetInnerLine(middle, new[] { new Position(25, 5) });
        ProvinceChanges changes = map.ReshapeBorders(reshape, Touch);

        Assert.True(changes.WasRefused);
        AssertConsistent(map, Touch, true);
        Assert.Equal(100, Area(map, left), 6);
        Assert.Empty(map.GetBorder(middle).InnerLine);
    }

    [Fact]
    public void A_junction_dropped_on_another_junction_is_refused()
    {
        ProvinceMap map = TwoSquares();
        BorderReshape reshape = new BorderReshape();
        reshape.MovePoint(PointNear(map, 10, 0), new Position(10, 10));

        Assert.True(map.ReshapeBorders(reshape, Touch).WasRefused);
        AssertConsistent(map, Touch, true);
    }

    [Fact]
    public void A_lake_pulled_away_from_its_island_is_refused()
    {
        // A big square with an island inside: the big province has a hole.
        ProvinceMap map = Square(30);
        Draw(map, 10, 10, 20, 10, 20, 20, 10, 20, 10, 10);
        Assert.Equal(2, map.ProvinceCount);
        string outer = map.Borders.Single(b => map.FullLine(b).Any(p => p.X == 30)).Id;
        Border border = map.GetBorder(outer);

        // The outer coast shrunk to a small square in a corner: it crosses
        // nothing, but the island would end up outside its province.
        List<Position> start = map.FullLine(border);
        Position corner = start[0];
        BorderReshape reshape = new BorderReshape();
        reshape.MovePoint(border.StartPointId, new Position(0, 0));
        reshape.SetInnerLine(outer, new[] { new Position(5, 0), new Position(5, 5), new Position(0, 5) });
        ProvinceChanges changes = map.ReshapeBorders(reshape, Touch);

        Assert.True(changes.WasRefused);
        Assert.Equal(corner, map.FullLine(map.GetBorder(outer))[0]);
        AssertConsistent(map, Touch, true);
    }

    [Fact]
    public void A_node_dropped_on_its_neighbour_becomes_one_node()
    {
        ProvinceMap map = TwoSquares();
        string middle = BorderBetween(map, 10, 0, 10, 10);
        BorderReshape reshape = new BorderReshape();
        reshape.SetInnerLine(middle, new[] { new Position(12, 4), new Position(12, 4.001), new Position(10, 10) });

        Assert.False(map.ReshapeBorders(reshape, Touch).WasRefused);
        Assert.Equal(new[] { new Position(12, 4) }, map.GetBorder(middle).InnerLine);
        AssertConsistent(map, Touch, true);
    }

    [Fact]
    public void A_node_of_a_border_that_no_longer_exists_is_refused()
    {
        ProvinceMap map = TwoSquares();
        BorderReshape reshape = new BorderReshape();
        reshape.SetInnerLine("no-such-border", new[] { new Position(1, 1) });
        Assert.True(map.ReshapeBorders(reshape, Touch).WasRefused);
        Assert.True(map.ReshapeBorders(new BorderReshape(), Touch).WasRefused);
    }
}
