// ElementTests.cs
//
// WHAT: checks the basic behaviour of points, borders, provinces and their
// extra fields: values are kept, lists are copied, loops are recognised.

using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests;

public sealed class ElementTests
{
    [Fact]
    public void Positions_with_the_same_numbers_are_equal()
    {
        Assert.Equal(new Position(1.5, -2), new Position(1.5, -2));
        Assert.NotEqual(new Position(1.5, -2), new Position(-2, 1.5));
    }

    [Fact]
    public void A_border_from_a_point_to_itself_is_a_loop()
    {
        Border loop = new Border("bd-1", "pt-a", "pt-a", new[] { new Position(1, 0), new Position(0, 1) });
        Border open = new Border("bd-2", "pt-a", "pt-b", new Position[0]);
        Assert.True(loop.IsLoop);
        Assert.False(open.IsLoop);
    }

    [Fact]
    public void A_border_keeps_its_own_copy_of_the_line()
    {
        List<Position> line = new List<Position> { new Position(1, 1) };
        Border border = new Border("bd-1", "pt-a", "pt-b", line);
        line.Add(new Position(2, 2));
        Assert.Single(border.InnerLine);
    }

    [Fact]
    public void Elements_without_extras_get_an_empty_bag()
    {
        MapPoint point = new MapPoint("pt-1", new Position(0, 0));
        Assert.Equal(0, point.Extras.Count);
    }

    [Fact]
    public void Extra_fields_are_sorted_by_name_and_can_be_looked_up()
    {
        ExtraFields extras = new ExtraFields(new[]
        {
            new KeyValuePair<string, string>("zeta", "1"),
            new KeyValuePair<string, string>("alpha", "\"text\""),
        });

        List<string> names = new List<string>();
        foreach (KeyValuePair<string, string> field in extras.All)
        {
            names.Add(field.Key);
        }

        Assert.Equal(new[] { "alpha", "zeta" }, names);
        Assert.True(extras.TryGet("zeta", out string raw));
        Assert.Equal("1", raw);
        Assert.False(extras.TryGet("missing", out _));
    }

    [Fact]
    public void A_province_keeps_its_rings_in_order()
    {
        ProvinceRing outer = new ProvinceRing(new[] { new BorderStep("bd-1", false) });
        ProvinceRing hole = new ProvinceRing(new[] { new BorderStep("bd-2", true) });
        Province province = new Province("pv-1", "Westmarch", new[] { outer, hole });
        Assert.Equal(2, province.Rings.Count);
        Assert.Equal("bd-2", province.Rings[1].Steps[0].BorderId);
        Assert.True(province.Rings[1].Steps[0].Reversed);
    }
}
