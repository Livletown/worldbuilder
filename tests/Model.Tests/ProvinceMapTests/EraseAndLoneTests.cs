// EraseAndLoneTests.cs
//
// WHAT: tests of step 6b's eraser and lone borders (ProvinceMap.EraseBorders,
// FindLoneBorderIds, FindBorderNear): erasing a border between two
// provinces joins them (the larger keeps its ID), erasing a coast opens a
// province and leaves lone lines, and lone lines can be closed again.
//
// WHY: the eraser removes things; a wrong rule here loses provinces the
// user did not mean to touch. Every test checks the whole map afterwards.

using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;
using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class EraseAndLoneTests
{
    [Fact]
    public void Erasing_the_border_between_two_provinces_joins_them_and_the_larger_keeps_its_ID()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, -1, 3, 11);
        string small = At(map, 1, 5).Id;
        string large = At(map, 8, 5).Id;
        string between = map.FindBorderNear(new Position(3, 5), 0.5)!;

        ProvinceChanges changes = map.EraseBorders(new[] { between });
        AssertConsistent(map, Snap, true);

        Assert.False(changes.WasRefused);
        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(large, At(map, 1, 5).Id);
        Assert.Equal(new[] { small }, changes.RemovedProvinceIds);
        Assert.Equal(100, Area(map, large), 6);
    }

    [Fact]
    public void Erasing_a_coast_opens_the_province_and_leaves_its_other_borders_as_lone_lines()
    {
        // A square drawn side by side: four borders, one province.
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 10, 0);
        Draw(map, 10, 0, 10, 10);
        Draw(map, 10, 10, 0, 10);
        Draw(map, 0, 10, 0, 0);
        Assert.Equal(1, map.ProvinceCount);
        string leftSide = map.FindBorderNear(new Position(0, 5), 0.5)!;

        ProvinceChanges changes = map.EraseBorders(new[] { leftSide });
        AssertConsistent(map, Snap, true);

        Assert.Equal(0, map.ProvinceCount);
        Assert.Single(changes.RemovedProvinceIds);
        Assert.Equal(3, map.FindLoneBorderIds().Count);
    }

    [Fact]
    public void Erasing_one_coast_of_a_split_square_removes_only_that_half()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, 0, 5, 10);
        string right = At(map, 8, 5).Id;
        string leftCoast = map.FindBorderNear(new Position(0, 5), 0.5)!;

        map.EraseBorders(new[] { leftCoast });
        AssertConsistent(map, Snap, true);

        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(right, At(map, 8, 5).Id);
        Assert.Null(map.FindProvinceAt(new Position(2, 5)));

        // The square's loop was cut at (0, 0), its start, and at the two ends
        // of the middle line: the left half's coast is two borders, and the
        // one not erased (from (0, 0) to (5, 0)) is now a lone line.
        Assert.Equal(new[] { map.FindBorderNear(new Position(2, 0), 0.5)! }, map.FindLoneBorderIds());
    }

    [Theory]
    [InlineData(10, 20)]  // a lake in the middle
    [InlineData(2, 8)]    // a lake to one side
    public void Erasing_the_shore_of_an_empty_lake_always_fills_the_lake(double from, double to)
    {
        // An empty lake: a province moved out of a hole leaves one.
        ProvinceMap map = Square(30);
        Draw(map, from, from, to, from, to, to, from, to, from, from);
        string outer = At(map, 25, 25).Id;
        string lake = At(map, (from + to) / 2, (from + to) / 2).Id;
        map.MoveProvince(lake, new Position(100, 0), 0, Snap);
        Assert.Null(map.FindProvinceAt(new Position((from + to) / 2, (from + to) / 2)));

        map.EraseBorders(new[] { map.FindBorderNear(new Position((from + to) / 2, from), 0.5)! });
        AssertConsistent(map, Snap, true);

        Assert.Equal(outer, At(map, (from + to) / 2, (from + to) / 2).Id);
        Assert.Equal(900, Area(map, outer), 6);
    }

    [Fact]
    public void A_lone_line_is_found_and_can_be_closed_into_a_province()
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 10, 0, 10, 10, 0, 10);
        List<string> lone = map.FindLoneBorderIds();
        Assert.Single(lone);
        Assert.Equal(0, map.ProvinceCount);

        // Its two ends are loose: one border end each.
        Border line = map.GetBorder(lone[0]);
        Assert.Equal(1, map.BorderCountAt(line.StartPointId));
        Assert.Equal(1, map.BorderCountAt(line.EndPointId));

        // Joining the two loose ends closes the area.
        Draw(map, 0, 10, 0, 0);
        Assert.Equal(1, map.ProvinceCount);
        Assert.Empty(map.FindLoneBorderIds());
        Assert.Equal(100, System.Math.Abs(Area(map, At(map, 5, 5).Id)), 6);
    }

    [Fact]
    public void Erasing_a_lone_line_removes_it_and_its_points()
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 10, 0, 10, 10);
        string line = map.FindLoneBorderIds()[0];

        ProvinceChanges changes = map.EraseBorders(new[] { line });
        AssertConsistent(map, Snap, true);

        Assert.False(changes.WasRefused);
        Assert.Empty(map.Borders);
        Assert.Empty(map.Points);
        Assert.Equal(2, changes.RemovedPointIds.Count);
    }

    [Fact]
    public void Erasing_an_island_coast_gives_its_land_to_the_larger_province_around_it()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        string outer = At(map, 1, 1).Id;
        string islandCoast = map.FindBorderNear(new Position(4.5, 3), 0.5)!;

        map.EraseBorders(new[] { islandCoast });
        AssertConsistent(map, Snap, true);

        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(outer, At(map, 4, 4).Id);
        Assert.Single(map.GetProvince(outer).Rings);
    }

    [Fact]
    public void Erasing_several_borders_at_once_joins_a_chain_of_provinces()
    {
        ProvinceMap map = Square(10);
        Draw(map, 2, -1, 2, 11);
        Draw(map, 4, -1, 4, 11);
        Draw(map, 6, -1, 6, 11);
        string largest = At(map, 8, 5).Id;  // 6 to 10: 40 square units
        List<string> borders = new List<string>
        {
            map.FindBorderNear(new Position(2, 5), 0.5)!,
            map.FindBorderNear(new Position(4, 5), 0.5)!,
            map.FindBorderNear(new Position(6, 5), 0.5)!,
        };

        map.EraseBorders(borders);
        AssertConsistent(map, Snap, true);

        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(largest, At(map, 1, 5).Id);
    }

    [Fact]
    public void Erasing_nothing_is_refused_and_the_nearest_border_is_found_only_when_near()
    {
        ProvinceMap map = Square(10);
        Assert.True(map.EraseBorders(new[] { "bd-does-not-exist" }).WasRefused);
        Assert.Null(map.FindBorderNear(new Position(5, 5), 1));
        Assert.NotNull(map.FindBorderNear(new Position(5, 0.5), 1));
    }
}
