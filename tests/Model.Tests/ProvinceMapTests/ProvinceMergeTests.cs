// ProvinceMergeTests.cs
//
// WHAT: merging two provinces: shared borders disappear, the first province
// keeps its ID and name, non-neighbours are refused.

using System;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ProvinceMergeTests
{
    [Fact]
    public void Merging_two_halves_gives_back_one_province()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, -1, 5, 11);
        string left = At(map, 2, 5).Id;
        string right = At(map, 8, 5).Id;
        int bordersBefore = map.Borders.Count;

        ProvinceChanges changes = map.MergeProvinces(left, right);
        AssertConsistent(map, Snap, true);

        Assert.False(changes.WasRefused);
        Assert.Equal(new[] { left }, changes.ChangedProvinceIds);
        Assert.Equal(new[] { right }, changes.RemovedProvinceIds);
        Assert.Single(changes.Borders.RemovedBorderIds);
        Assert.Equal(bordersBefore - 1, map.Borders.Count);
        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(100, Area(map, left), 6);
        Assert.Equal(left, At(map, 8, 5).Id);
    }

    [Fact]
    public void Merging_a_province_with_the_one_around_it_fills_the_hole()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        string outer = At(map, 1, 1).Id;
        string island = At(map, 4, 4).Id;

        ProvinceChanges changes = map.MergeProvinces(outer, island);
        AssertConsistent(map, Snap, true);

        Assert.Equal(new[] { island }, changes.RemovedProvinceIds);
        Assert.Single(map.GetProvince(outer).Rings);
        Assert.Equal(100, Area(map, outer), 6);
        Assert.Single(changes.RemovedPointIds);  // the island's only junction
    }

    [Fact]
    public void Merging_the_other_way_round_keeps_the_other_ID()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, -1, 5, 11);
        string left = At(map, 2, 5).Id;
        string right = At(map, 8, 5).Id;

        map.MergeProvinces(right, left);

        Assert.True(map.HasProvince(right));
        Assert.False(map.HasProvince(left));
    }

    [Fact]
    public void Provinces_that_share_no_border_are_not_merged()
    {
        ProvinceMap map = Square(10);
        Draw(map, 20, 0, 30, 0, 30, 10, 20, 10, 20, 0);
        string first = At(map, 5, 5).Id;
        string second = At(map, 25, 5).Id;

        ProvinceChanges changes = map.MergeProvinces(first, second);

        Assert.True(changes.WasRefused);
        Assert.NotNull(changes.RefusalReason);
        Assert.Equal(2, map.ProvinceCount);
    }

    [Fact]
    public void Provinces_touching_only_at_a_corner_are_not_merged()
    {
        ProvinceMap map = Square(10);
        Draw(map, 10, 10, 20, 10, 20, 20, 10, 20, 10, 10);

        ProvinceChanges changes = map.MergeProvinces(At(map, 5, 5).Id, At(map, 15, 15).Id);

        Assert.True(changes.WasRefused);
    }

    [Fact]
    public void Merging_across_a_border_split_by_a_third_line_removes_every_shared_piece()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, -1, 5, 11);
        Draw(map, 5, 5, 2, 5);  // a loose line from the middle border into the left half
        string left = At(map, 2, 2).Id;
        string right = At(map, 8, 5).Id;

        map.MergeProvinces(left, right);
        AssertConsistent(map, Snap, true);

        Assert.Equal(1, map.ProvinceCount);
        Assert.Equal(100, Area(map, left), 6);
    }

    [Fact]
    public void Merging_one_cell_of_a_grid_into_its_neighbour_leaves_the_others_alone()
    {
        ProvinceMap map = new ProvinceMap();
        for (int i = 0; i <= 3; i++)
        {
            Draw(map, 0, i * 5, 15, i * 5);
            Draw(map, i * 5, 0, i * 5, 15);
        }

        Province corner = At(map, 12, 12);
        map.MergeProvinces(At(map, 2, 2).Id, At(map, 7, 2).Id);
        AssertConsistent(map, Snap, true);

        Assert.Equal(8, map.ProvinceCount);
        Assert.Same(corner, At(map, 12, 12));
    }

    [Fact]
    public void Unknown_or_identical_IDs_are_errors()
    {
        ProvinceMap map = Square(10);
        string id = map.Provinces[0].Id;
        Assert.Throws<ArgumentException>(() => map.MergeProvinces(id, "pv-missing"));
        Assert.Throws<ArgumentException>(() => map.MergeProvinces(id, id));
    }

    private const double Snap = BorderGraphTests.Shapes.Snap;
}
