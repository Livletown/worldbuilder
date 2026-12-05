// ProvinceOpeningTests.cs
//
// WHAT: building a ProvinceMap from existing elements (an opened file), and
// the shape checks made then: crossing borders, points at the same place,
// provinces that are not exactly one closed area.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ProvinceOpeningTests
{
    [Fact]
    public void A_drawn_map_can_be_rebuilt_from_its_elements()
    {
        ProvinceMap drawn = Square(10);
        Draw(drawn, 5, -1, 5, 11);
        Draw(drawn, 2, 2, 3, 2, 3, 3, 2, 3, 2, 2);

        ProvinceMap opened = new ProvinceMap(drawn.Points, drawn.Borders, drawn.Provinces);

        Assert.Equal(drawn.ProvinceCount, opened.ProvinceCount);
        AssertConsistent(opened, 1, true);
        for (int i = 0; i < drawn.ProvinceCount; i++)
        {
            Assert.Equal(drawn.Provinces[i].Id, opened.Provinces[i].Id);
            Assert.Equal(drawn.Provinces[i].Rings.Count, opened.Provinces[i].Rings.Count);
        }
    }

    [Fact]
    public void Rings_written_in_the_other_direction_are_accepted()
    {
        ProvinceMap opened = new ProvinceMap(TrianglePoints(), TriangleBorders(),
            new[] { new Province("pv-t", "T", new[] { Ring(("bd-ca", true), ("bd-bc", true), ("bd-ab", true)) }) });

        Assert.Equal("pv-t", opened.FindProvinceAt(new Position(4, 2)));
        Assert.Equal("pv-t", opened.ProvinceOnLeftOf(new BorderStep("bd-ab", false)));

        // The ring is rewritten in the standard direction (FaceCycle.cs), keeping name and ID.
        Province province = opened.GetProvince("pv-t");
        Assert.Equal("T", province.Name);
        Assert.Equal("pv-t", opened.ProvinceOnLeftOf(province.Rings[0].Steps[0]));
        AssertConsistent(opened, 1, true);
    }

    [Fact]
    public void Areas_without_a_province_are_allowed_until_an_edit_touches_them()
    {
        ProvinceMap opened = new ProvinceMap(TrianglePoints(), TriangleBorders(), new Province[0]);
        Assert.Equal(0, opened.ProvinceCount);
        Assert.Null(opened.FindProvinceAt(new Position(4, 2)));

        // A line across the empty area: both pieces become provinces (rule in ProvinceMap.cs).
        ProvinceChanges changes = opened.AddLine(new[] { new Position(5, -1), new Position(5, 9) }, 1);
        Assert.Equal(2, changes.AddedProvinceIds.Count);
    }

    [Fact]
    public void A_hole_ring_listed_first_is_put_back_in_order()
    {
        ProvinceMap drawn = Square(10);
        Draw(drawn, 3, 3, 6, 3, 6, 6, 3, 6, 3, 3);
        Province around = At(drawn, 1, 1);
        Province swapped = new Province(around.Id, "Around", new[] { around.Rings[1], around.Rings[0] });
        List<Province> provinces = new List<Province> { swapped, At(drawn, 4, 4) };

        ProvinceMap opened = new ProvinceMap(drawn.Points, drawn.Borders, provinces);

        AssertConsistent(opened, 1, true);
        Assert.Equal(around.Rings[0].Steps, opened.GetProvince(around.Id).Rings[0].Steps);
    }

    [Fact]
    public void Crossing_borders_are_reported()
    {
        MapPoint[] points =
        {
            new MapPoint("pt-a", new Position(0, 5)), new MapPoint("pt-b", new Position(10, 5)),
            new MapPoint("pt-c", new Position(5, 0)), new MapPoint("pt-d", new Position(5, 10)),
        };
        Border[] borders = { Straight("bd-1", "pt-a", "pt-b"), Straight("bd-2", "pt-c", "pt-d") };

        List<string> problems = ProvinceMap.FindProblems(points, borders, new Province[0]);

        Assert.Single(problems);
        Assert.Contains("'bd-1'", problems[0]);
        Assert.Contains("'bd-2'", problems[0]);
        Assert.Throws<ArgumentException>(() => new ProvinceMap(points, borders, new Province[0]));
    }

    [Fact]
    public void A_border_crossing_itself_is_reported()
    {
        // (0,0) to (10,10), down to (10,0), then to (0,10): the two diagonals cross at (5,5).
        MapPoint[] points = { new MapPoint("pt-a", new Position(0, 0)), new MapPoint("pt-b", new Position(0, 10)) };
        Border[] borders = { new Border("bd-z", "pt-a", "pt-b", new[] { new Position(10, 10), new Position(10, 0) }) };

        List<string> problems = ProvinceMap.FindProblems(points, borders, new Province[0]);

        Assert.Single(problems);
        Assert.Contains("itself", problems[0]);
    }

    [Fact]
    public void A_border_ending_on_another_without_a_junction_is_reported()
    {
        MapPoint[] points =
        {
            new MapPoint("pt-a", new Position(0, 5)), new MapPoint("pt-b", new Position(10, 5)),
            new MapPoint("pt-c", new Position(5, 0)), new MapPoint("pt-d", new Position(5, 5)),
        };
        Border[] borders = { Straight("bd-1", "pt-a", "pt-b"), Straight("bd-2", "pt-c", "pt-d") };

        Assert.Single(ProvinceMap.FindProblems(points, borders, new Province[0]));
    }

    [Fact]
    public void Two_points_at_the_same_place_are_reported()
    {
        MapPoint[] points = { new MapPoint("pt-a", new Position(1, 1)), new MapPoint("pt-b", new Position(1, 1)) };

        List<string> problems = ProvinceMap.FindProblems(points, new Border[0], new Province[0]);

        Assert.Single(problems);
        Assert.Contains("same place", problems[0]);
    }

    [Fact]
    public void A_hole_lying_outside_its_province_is_reported()
    {
        // Two separate triangles: one province claims the second as a hole.
        List<MapPoint> points = new List<MapPoint>(TrianglePoints());
        points.Add(new MapPoint("pt-x", new Position(20, 0)));
        List<Border> borders = new List<Border>(TriangleBorders());
        borders.Add(new Border("bd-x", "pt-x", "pt-x", new[] { new Position(25, 0), new Position(25, 5) }));
        Province province = new Province("pv-t", "T", new[]
        {
            Ring(("bd-ab", false), ("bd-bc", false), ("bd-ca", false)),
            Ring(("bd-x", false)),
        });

        List<string> problems = ProvinceMap.FindProblems(points, borders, new[] { province });

        Assert.Single(problems);
        Assert.Contains("pv-t", problems[0]);
    }

    [Fact]
    public void Two_provinces_on_one_area_are_reported()
    {
        Province first = new Province("pv-1", "One", new[] { Ring(("bd-ab", false), ("bd-bc", false), ("bd-ca", false)) });
        Province second = new Province("pv-2", "Two", new[] { Ring(("bd-ab", false), ("bd-bc", false), ("bd-ca", false)) });

        List<string> problems = ProvinceMap.FindProblems(TrianglePoints(), TriangleBorders(), new[] { first, second });

        Assert.Single(problems);
        Assert.Contains("same area", problems[0]);
    }

    [Fact]
    public void A_province_naming_a_missing_border_is_reported()
    {
        Province province = new Province("pv-1", "One", new[] { Ring(("bd-nope", false)) });
        List<string> problems = ProvinceMap.FindProblems(TrianglePoints(), TriangleBorders(), new[] { province });
        Assert.Single(problems);
    }

    [Fact]
    public void A_province_missing_one_border_of_its_area_is_reported()
    {
        Province province = new Province("pv-1", "One", new[] { Ring(("bd-ab", false), ("bd-bc", false)) });
        Assert.Single(ProvinceMap.FindProblems(TrianglePoints(), TriangleBorders(), new[] { province }));
    }

    internal static MapPoint[] TrianglePoints()
    {
        return new[]
        {
            new MapPoint("pt-a", new Position(0, 0)), new MapPoint("pt-b", new Position(10, 0)),
            new MapPoint("pt-c", new Position(5, 8)),
        };
    }

    internal static Border[] TriangleBorders()
    {
        return new[] { Straight("bd-ab", "pt-a", "pt-b"), Straight("bd-bc", "pt-b", "pt-c"), Straight("bd-ca", "pt-c", "pt-a") };
    }

    private static Border Straight(string id, string start, string end)
    {
        return new Border(id, start, end, new Position[0]);
    }

    private static ProvinceRing Ring(params (string Border, bool Reversed)[] steps)
    {
        List<BorderStep> list = new List<BorderStep>();
        foreach ((string border, bool reversed) in steps)
        {
            list.Add(new BorderStep(border, reversed));
        }

        return new ProvinceRing(list);
    }
}
