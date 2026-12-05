// ProvinceDrawingTests.cs
//
// WHAT: drawing lines on a ProvinceMap: closed areas become provinces, a
// line across a province splits it, islands and provinces inside provinces
// become holes, loose lines change nothing.

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ProvinceDrawingTests
{
    [Fact]
    public void An_empty_map_has_no_province()
    {
        ProvinceMap map = new ProvinceMap();
        Assert.Equal(0, map.ProvinceCount);
        Assert.Null(map.FindProvinceAt(new Position(5, 5)));
    }

    [Fact]
    public void A_closed_square_becomes_one_province_with_an_empty_name()
    {
        ProvinceMap map = new ProvinceMap();
        ProvinceChanges changes = Draw(map, 0, 0, 10, 0, 10, 10, 0, 10, 0, 0);

        Assert.Single(changes.AddedProvinceIds);
        Province province = map.GetProvince(changes.AddedProvinceIds[0]);
        Assert.Equal(string.Empty, province.Name);
        Assert.Single(province.Rings);
        Assert.Equal(100, Area(map, province.Id), 6);
        Assert.Equal(province.Id, map.FindProvinceAt(new Position(5, 5)));
        Assert.Null(map.FindProvinceAt(new Position(15, 5)));
    }

    [Fact]
    public void An_open_line_makes_no_province()
    {
        ProvinceMap map = new ProvinceMap();
        ProvinceChanges changes = Draw(map, 0, 0, 10, 0, 10, 10);
        Assert.Empty(changes.AddedProvinceIds);
        Assert.Equal(0, map.ProvinceCount);
    }

    [Fact]
    public void Closing_an_open_line_with_a_second_line_makes_a_province()
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 10, 0, 10, 10);
        ProvinceChanges changes = Draw(map, 10, 10, 0, 10, 0, 0);
        Assert.Single(changes.AddedProvinceIds);
        Assert.Equal(1, map.ProvinceCount);
    }

    [Fact]
    public void A_line_across_a_province_splits_it_and_the_larger_part_keeps_the_ID()
    {
        ProvinceMap map = Square(10);
        string original = map.Provinces[0].Id;

        // Cuts the square into a 7-wide part (left) and a 3-wide part (right).
        ProvinceChanges changes = Draw(map, 7, -5, 7, 15);

        Assert.Equal(new[] { original }, changes.ChangedProvinceIds);
        Assert.Single(changes.AddedProvinceIds);
        Assert.Empty(changes.RemovedProvinceIds);
        Assert.Equal(original, At(map, 2, 5).Id);
        Assert.Equal(changes.AddedProvinceIds[0], At(map, 9, 5).Id);
        Assert.Equal(70, Area(map, original), 6);
        Assert.Equal(30, Area(map, changes.AddedProvinceIds[0]), 6);
    }

    [Fact]
    public void A_line_across_several_provinces_splits_each_of_them()
    {
        ProvinceMap map = Square(10);
        Draw(map, 5, 0, 5, 10);
        Assert.Equal(2, map.ProvinceCount);

        ProvinceChanges changes = Draw(map, -2, 4, 12, 4);
        Assert.Equal(4, map.ProvinceCount);
        Assert.Equal(2, changes.AddedProvinceIds.Count);
        Assert.Equal(2, changes.ChangedProvinceIds.Count);
    }

    [Fact]
    public void A_loose_line_inside_a_province_changes_no_province()
    {
        ProvinceMap map = Square(10);
        Province before = map.Provinces[0];

        ProvinceChanges changes = Draw(map, 3, 3, 6, 6);

        Assert.Empty(changes.AddedProvinceIds);
        Assert.Empty(changes.ChangedProvinceIds);
        Assert.Same(before, map.Provinces[0]);
    }

    [Fact]
    public void A_loose_line_from_the_edge_into_a_province_keeps_it_whole_with_updated_borders()
    {
        ProvinceMap map = Square(10);
        string id = map.Provinces[0].Id;

        ProvinceChanges changes = Draw(map, 5, 0, 5, 6);

        Assert.Empty(changes.AddedProvinceIds);
        Assert.Equal(new[] { id }, changes.ChangedProvinceIds);
        Assert.Equal(100, Area(map, id), 6);
    }

    [Fact]
    public void An_island_drawn_inside_a_province_becomes_a_hole_and_a_new_province()
    {
        ProvinceMap map = Square(10);
        string sea = map.Provinces[0].Id;

        ProvinceChanges changes = Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);

        Assert.Single(changes.AddedProvinceIds);
        string island = changes.AddedProvinceIds[0];
        Assert.Equal(2, map.GetProvince(sea).Rings.Count);  // outer edge and the island's hole
        Assert.Equal(91, Area(map, sea), 6);
        Assert.Equal(9, Area(map, island), 6);
        Assert.Equal(island, At(map, 4, 4).Id);
        Assert.Equal(sea, At(map, 1, 1).Id);
    }

    [Fact]
    public void A_large_island_does_not_take_the_ID_of_the_province_around_it()
    {
        ProvinceMap map = Square(20);
        string around = map.Provinces[0].Id;

        // The island (area 256) is larger than what is left around it (144).
        ProvinceChanges changes = Draw(map, 2, 2, 18, 2, 18, 18, 2, 18, 2, 2);

        Assert.Equal(new[] { around }, changes.ChangedProvinceIds);
        Assert.Equal(around, At(map, 1, 1).Id);
        Assert.Equal(changes.AddedProvinceIds[0], At(map, 10, 10).Id);
    }

    [Fact]
    public void Two_mirror_image_pieces_always_give_the_ID_to_the_same_piece()
    {
        // The review of step 2b saw the ID go left or right at random here,
        // because the two areas differed in their last digit.
        for (int run = 0; run < 20; run++)
        {
            ProvinceMap map = new ProvinceMap();
            Draw(map, 0.1, 0.1, 10.3, 0.1, 10.3, 7.7, 0.1, 7.7, 0.1, 0.1);
            Draw(map, -1, 3.9, 11.3, 3.9);
            string top = At(map, 5, 2).Id;
            Draw(map, 5.2, -1, 5.2, 8.7);
            Assert.Equal(top, At(map, 2, 2).Id);  // the piece whose corner comes first by position
        }
    }

    [Fact]
    public void An_island_on_a_lake_on_an_island_nests_correctly()
    {
        ProvinceMap map = Square(30);
        Draw(map, 5, 5, 25, 5, 25, 25, 5, 25, 5, 5);      // island
        Draw(map, 10, 10, 20, 10, 20, 20, 10, 20, 10, 10); // lake on the island
        Draw(map, 14, 14, 16, 14, 16, 16, 14, 16, 14, 14); // islet on the lake

        Assert.Equal(4, map.ProvinceCount);
        Assert.Equal(900 - 400, Area(map, At(map, 1, 1).Id), 6);
        Assert.Equal(400 - 100, Area(map, At(map, 7, 7).Id), 6);
        Assert.Equal(100 - 4, Area(map, At(map, 12, 12).Id), 6);
        Assert.Equal(4, Area(map, At(map, 15, 15).Id), 6);
    }

    [Fact]
    public void A_province_touching_its_neighbour_from_inside_at_one_point_is_not_a_hole()
    {
        ProvinceMap map = Square(10);
        // A triangle hanging from the top edge, touching it at one junction only.
        Draw(map, 5, 0, 7, 5, 3, 5, 5, 0);

        Assert.Equal(2, map.ProvinceCount);
        Assert.Equal(10, Area(map, At(map, 5, 3).Id), 6);
        Assert.Equal(90, Area(map, At(map, 1, 8).Id), 6);
    }

    [Fact]
    public void Connecting_an_island_to_the_coast_with_a_line_keeps_both_provinces()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        string sea = At(map, 1, 1).Id;

        ProvinceChanges changes = Draw(map, 0, 4, 3, 4);

        Assert.Empty(changes.AddedProvinceIds);
        Assert.Equal(2, map.ProvinceCount);
        Assert.Equal(91, Area(map, sea), 6);
    }

    [Fact]
    public void A_line_cutting_through_an_island_and_its_surroundings_splits_both()
    {
        ProvinceMap map = Square(10);
        Draw(map, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);

        Draw(map, -1, 4.5, 11, 4.5);

        Assert.Equal(4, map.ProvinceCount);
    }

    [Fact]
    public void Untouched_provinces_keep_the_very_same_object()
    {
        ProvinceMap map = Square(10);
        Draw(map, 10, 0, 20, 0, 20, 10, 10, 10);
        Province right = At(map, 15, 5);

        Draw(map, 2, -1, 2, 11);  // only cuts the left square

        Assert.Same(right, At(map, 15, 5));
    }

    [Fact]
    public void A_split_piece_copies_the_name_of_the_province_it_was_cut_from()
    {
        ProvinceMap map = new ProvinceMap(
            new[] { new MapPoint("pt-a", new Position(0, 0)) },
            new[] { new Border("bd-a", "pt-a", "pt-a", new[] { new Position(10, 0), new Position(10, 10), new Position(0, 10) }) },
            new[] { new Province("pv-a", "Westmarch", new[] { new ProvinceRing(new[] { new BorderStep("bd-a", false) }) }) });

        ProvinceChanges changes = map.AddLine(new[] { new Position(3, -1), new Position(3, 11) }, 1);
        AssertConsistent(map, 1, true);

        Assert.Equal("Westmarch", map.GetProvince("pv-a").Name);
        Assert.Equal("Westmarch", map.GetProvince(changes.AddedProvinceIds[0]).Name);
    }

    [Fact]
    public void A_figure_eight_gives_two_provinces()
    {
        ProvinceMap map = new ProvinceMap();
        Draw(map, 0, 0, 10, 10, 10, 0, 0, 10, 0, 0);
        Assert.Equal(2, map.ProvinceCount);
    }

    [Fact]
    public void A_grid_drawn_line_by_line_gives_one_province_per_cell()
    {
        ProvinceMap map = new ProvinceMap();
        for (int i = 0; i <= 4; i++)
        {
            Draw(map, 0, i * 5, 20, i * 5);
            Draw(map, i * 5, 0, i * 5, 20);
        }

        Assert.Equal(16, map.ProvinceCount);
        foreach (Province province in map.Provinces)
        {
            Assert.Equal(25, Area(map, province.Id), 6);
        }
    }
}
