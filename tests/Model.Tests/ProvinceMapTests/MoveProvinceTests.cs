// MoveProvinceTests.cs
//
// WHAT: tests of step 6b's "move province" (ProvinceMap.MoveProvince): a
// moved province keeps its ID and name, never takes land from its
// neighbours, and with fitting closes thin gaps against them.
//
// WHY: moving rebuilds a province's borders; these tests check the area
// numbers and the whole map after every move.

using FantasyMap.Model.Geometry;
using Xunit;

using static FantasyMap.Model.Tests.BorderGraphTests.Shapes;
using static FantasyMap.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace FantasyMap.Model.Tests.ProvinceMapTests;

public sealed class MoveProvinceTests
{
    [Fact]
    public void A_moved_island_keeps_its_ID_and_area_and_leaves_its_old_place_empty()
    {
        ProvinceMap map = Square(10);
        string id = At(map, 5, 5).Id;

        ProvinceChanges changes = map.MoveProvince(id, new Position(20, 5), 0, Snap);
        AssertConsistent(map, Snap, true);

        Assert.False(changes.WasRefused);
        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(id, At(map, 25, 10).Id);
        Assert.Null(map.FindProvinceAt(new Position(5, 5)));
        Assert.Equal(100, Area(map, id), 6);
    }

    [Fact]
    public void A_province_moved_over_a_neighbour_takes_only_the_empty_part()
    {
        ProvinceMap map = TwoSquares(20);
        string left = At(map, 5, 5).Id;
        string right = At(map, 25, 5).Id;

        map.MoveProvince(right, new Position(-15, 0), 0, Snap);
        AssertConsistent(map, Snap, true);

        Assert.Equal(100, Area(map, left), 6);
        Assert.Equal(50, Area(map, right), 6);  // 5 to 15: the half over "left" is cut off
        Assert.Equal(left, At(map, 7, 5).Id);
        Assert.Equal(right, At(map, 12, 5).Id);

        // They now share a border, so they could be merged.
        Assert.False(map.MergeProvinces(left, right).WasRefused);
    }

    [Fact]
    public void Fitting_closes_a_thin_gap_against_the_neighbour()
    {
        ProvinceMap map = TwoSquares(12);  // a gap of 2 between them
        string left = At(map, 5, 5).Id;
        string right = At(map, 15, 5).Id;

        map.MoveProvince(right, new Position(-1, 0), 3, Snap);  // gap of 1 left, fit distance 3
        AssertConsistent(map, Snap, true);

        Assert.Equal(100, Area(map, left), 6);
        Assert.Equal(110, Area(map, right), 6);  // 10 to 21
        Assert.False(map.MergeProvinces(left, right).WasRefused);
    }

    [Fact]
    public void Without_fitting_the_same_gap_stays_open()
    {
        ProvinceMap map = TwoSquares(12);
        string right = At(map, 15, 5).Id;

        map.MoveProvince(right, new Position(-1, 0), 0, Snap * 0.25);
        AssertConsistent(map, Snap * 0.25, true);

        Assert.Equal(100, Area(map, right), 6);
        Assert.Null(map.FindProvinceAt(new Position(10.5, 5)));
    }

    [Fact]
    public void Fitting_in_place_closes_the_gap_without_moving()
    {
        ProvinceMap map = TwoSquares(11);  // a gap of 1
        string right = At(map, 15, 5).Id;

        map.MoveProvince(right, new Position(0, 0), 2, Snap * 0.25);
        AssertConsistent(map, Snap * 0.25, true);

        Assert.Equal(110, Area(map, right), 6);
    }

    [Fact]
    public void A_province_cut_in_two_by_a_neighbour_keeps_its_ID_on_the_larger_piece()
    {
        ProvinceMap map = Square(10);
        Draw(map, 30, 2, 60, 2, 60, 8, 30, 8, 30, 2);
        string wide = At(map, 45, 5).Id;

        // Lands from x = -5 to 25 over the square (0 to 10): pieces -5..0 and 10..25.
        map.MoveProvince(wide, new Position(-35, 0), 0, Snap);
        AssertConsistent(map, Snap, true);

        Assert.Equal(3, map.ProvinceCount);
        Assert.Equal(wide, At(map, 20, 5).Id);
        Assert.NotEqual(wide, At(map, -2, 5).Id);
        Assert.Equal(90, Area(map, wide), 6);
    }

    [Fact]
    public void A_province_sharing_a_border_moves_away_and_its_neighbour_keeps_that_border()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, -1, 5, 11);
        string left = At(map, 2, 5).Id;
        string right = At(map, 8, 5).Id;

        map.MoveProvince(right, new Position(30, 0), 0, Snap);
        AssertConsistent(map, Snap, true);

        Assert.Equal(50, Area(map, left), 6);
        Assert.Equal(50, Area(map, right), 6);
        Assert.Equal(right, At(map, 38, 5).Id);
        Assert.Null(map.FindProvinceAt(new Position(8, 5)));
    }

    [Fact]
    public void Dropping_a_province_entirely_onto_another_is_refused()
    {
        ProvinceMap map = Square(10);
        Draw(map, 20, 3, 23, 3, 23, 6, 20, 6, 20, 3);
        string small = At(map, 21, 4).Id;

        ProvinceChanges changes = map.MoveProvince(small, new Position(-17, 0), 0, Snap);
        Assert.True(changes.WasRefused);
    }

    [Fact]
    public void A_province_with_a_hole_cannot_be_moved_yet()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        string outer = At(map, 1, 1).Id;
        Assert.True(map.MoveProvince(outer, new Position(30, 0), 0, Snap).WasRefused);
    }

    // Two 10 x 10 squares, the second starting at x = secondX.
    private static ProvinceMap TwoSquares(double secondX)
    {
        ProvinceMap map = Square(10);
        double x = secondX;
        Draw(map, x, 0, x + 10, 0, x + 10, 10, x, 10, x, 0);
        return map;
    }
}
