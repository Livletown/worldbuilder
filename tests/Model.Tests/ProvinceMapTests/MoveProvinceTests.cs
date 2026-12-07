// MoveProvinceTests.cs
//
// WHAT: tests of step 6b's "move province" (ProvinceMap.MoveProvince): a
// moved province keeps its ID and name, never takes land from its
// neighbours, and with fitting closes thin gaps against them.
//
// WHY: moving rebuilds a province's borders; these tests check the area
// numbers and the whole map after every move.

using System.Collections.Generic;
using System.Linq;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;
using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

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

    // Step 10b bug (a map of the project owner): a province moved so that
    // its edge runs a hair inside a round neighbour's border used to erase
    // that shared piece; the neighbour then vanished, its borders left as
    // lone lines. Every move over the neighbour must now keep it whole.
    [Fact]
    public void A_province_moved_along_a_round_neighbour_never_destroys_it()
    {
        for (int dx = 40; dx <= 180; dx += 20)
        {
            for (int dy = -40; dy <= 40; dy += 10)
            {
                foreach (double fit in new[] { 0.0, 10.0, 20.0 })
                {
                    ProvinceMap map = RoundNeighbourAndAQuadrilateral();
                    string round = map.FindProvinceAt(new Position(200, 0))!;
                    string moved = map.FindProvinceAt(new Position(30, 0))!;

                    ProvinceChanges changes = map.MoveProvince(moved, new Position(dx, dy), fit, 4);
                    if (changes.WasRefused)
                    {
                        continue;
                    }

                    Assert.True(map.HasProvince(round), $"moving by ({dx}, {dy}) with fit {fit} destroyed the neighbour");
                    AssertConsistent(map, 4, true);
                }
            }
        }
    }

    // A round province (radius 60 round (200, 0), slightly wavy, one closed
    // border) and a four-sided one round (30, 0), apart from each other.
    private static ProvinceMap RoundNeighbourAndAQuadrilateral()
    {
        ProvinceMap map = new ProvinceMap();
        List<Position> ring = new List<Position>();
        for (int i = 0; i < 40; i++)
        {
            double a = 2 * System.Math.PI * i / 40;
            ring.Add(new Position(200 + (60 * System.Math.Cos(a)) + (3 * System.Math.Sin(7 * a)), 60 * System.Math.Sin(a)));
        }

        ring.Add(ring[0]);
        map.AddLine(ring, 2);
        map.AddLine(Line(0, -50, 60, -40, 70, 40, -10, 50, 0, -50), 2);
        return map;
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
    public void A_province_with_a_hole_moves_with_its_hole_and_leaves_the_island_alone()
    {
        // Fix after 0.41.0: a province with a hole used to be refused.
        // Moved alone, its hole goes with it; the island inside is not
        // moved (not asked) and keeps its land, as any neighbour does.
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        string outer = At(map, 1, 1).Id;
        string island = At(map, 4.5, 4.5).Id;

        ProvinceChanges changes = map.MoveProvince(outer, new Position(30, 0), 0, Snap);

        Assert.False(changes.WasRefused, changes.RefusalReason);
        AssertConsistent(map, Snap, false);
        Assert.Equal(outer, At(map, 31, 1).Id);
        Assert.Null(map.FindProvinceAt(new Position(34.5, 4.5)));
        Assert.Equal(island, At(map, 4.5, 4.5).Id);
        Assert.Null(map.FindProvinceAt(new Position(1, 1)));
    }

    [Fact]
    public void Fitting_against_a_jagged_neighbour_leaves_no_empty_sliver_and_one_province()
    {
        // The neighbour's right side zigzags between x = 10 and 10.6.
        List<double> xy = new List<double> { 0, 0, 10, 0 };
        for (int y = 1; y < 10; y++)
        {
            xy.Add(y % 2 == 1 ? 10.6 : 10);
            xy.Add(y);
        }

        xy.AddRange(new double[] { 10, 10, 0, 10, 0, 0 });
        ProvinceMap map = new ProvinceMap();
        map.AddLine(Line(xy.ToArray()), 0.1);
        map.AddLine(Line(30, 0, 40, 0, 40, 10, 30, 10, 30, 0), 0.1);
        string moved = At(map, 35, 5).Id;

        ProvinceChanges changes = map.MoveProvince(moved, new Position(-19, 0), 1.5, 0.1);
        AssertConsistent(map, 0.1, true);

        Assert.False(changes.WasRefused);
        Assert.Equal(2, map.ProvinceCount);
        // Along the contact, no empty sliver is left. (Near the two ends of
        // the contact, the moved square's corners may be cut diagonally, by
        // up to the fit distance: a known limit, see the step report.)
        for (double y = 1.75; y < 8.5; y += 0.5)
        {
            Assert.NotNull(map.FindProvinceAt(new Position(10.7, y)));
        }
    }

    [Fact]
    public void A_wide_bay_between_two_arms_is_not_taken_as_a_gap()
    {
        // A U shape whose arms land on a bar: the bay between the arms
        // (8 wide, much wider than the fit distance) must stay empty.
        ProvinceMap map = new ProvinceMap();
        map.AddLine(Line(0, 0, 30, 0, 30, 4, 0, 4, 0, 0), Snap);
        map.AddLine(Line(50, 0, 56, 0, 56, 20, 64, 20, 64, 0, 70, 0, 70, 30, 50, 30, 50, 0), Snap);
        string u = At(map, 60, 25).Id;

        map.MoveProvince(u, new Position(-45, 3), 2, Snap);
        AssertConsistent(map, Snap, false);

        Assert.Equal(2, map.ProvinceCount);
        Assert.Null(map.FindProvinceAt(new Position(15, 12)));
    }

    [Fact]
    public void A_province_dropped_on_a_lone_line_stays_one_province()
    {
        ProvinceMap map = Square(10);
        Draw(map, 25, -5, 25, 15);  // a lone line
        string id = At(map, 5, 5).Id;

        map.MoveProvince(id, new Position(20, 0), 0, Snap);
        AssertConsistent(map, Snap, true);

        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(100, Area(map, id), 6);
    }

    [Fact]
    public void Fitting_with_nothing_near_is_refused_and_keeps_the_borders()
    {
        ProvinceMap map = Square(10);
        string id = At(map, 5, 5).Id;
        string before = string.Join(",", map.Borders.Select(border => border.Id));

        Assert.True(map.MoveProvince(id, new Position(0, 0), 2, Snap).WasRefused);
        Assert.Equal(before, string.Join(",", map.Borders.Select(border => border.Id)));
        Assert.Equal(1, map.ProvinceCount);
    }

    [Fact]
    public void A_refused_move_called_directly_leaves_the_map_as_it_was()
    {
        ProvinceMap map = Square(10);
        Draw(map, 20, 3, 23, 3, 23, 6, 20, 6, 20, 3);
        string small = At(map, 21, 4).Id;
        int borders = map.Borders.Count;

        Assert.True(map.MoveProvince(small, new Position(-17, 0), 0, Snap).WasRefused);
        AssertConsistent(map, Snap, true);
        Assert.Equal(2, map.ProvinceCount);
        Assert.Equal(borders, map.Borders.Count);
        Assert.Equal(small, At(map, 21, 4).Id);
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
