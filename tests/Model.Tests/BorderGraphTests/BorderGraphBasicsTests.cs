// BorderGraphBasicsTests.cs
//
// WHAT: checks building a graph from existing points and borders (as when a
// map file is opened), the degree of junctions, and FindSnapTarget, which the
// drawing tools will use to show where a click lands.

using System;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class BorderGraphBasicsTests
{
    private static BorderGraph Island()
    {
        return new BorderGraph(
            new[] { new MapPoint("pt-a", new Position(0, 0)) },
            new[] { new Border("bd-coast", "pt-a", "pt-a", Line(10, 0, 10, 10, 0, 10)) });
    }

    [Fact]
    public void A_graph_can_be_built_from_existing_points_and_borders()
    {
        BorderGraph graph = Island();
        Assert.Equal(1, graph.PointCount);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(5, graph.FullLine(graph.GetBorder("bd-coast")).Count);
        GraphChecks.AssertClean(graph, Snap);
    }

    [Fact]
    public void A_loop_counts_twice_in_the_degree_of_its_point()
    {
        BorderGraph graph = Island();
        Assert.Equal(2, graph.DegreeOf("pt-a"));
        Assert.Equal(new[] { "bd-coast", "bd-coast" }, graph.BorderIdsAt("pt-a"));
    }

    [Fact]
    public void Repeated_IDs_and_missing_points_are_refused()
    {
        MapPoint a = new MapPoint("pt-a", new Position(0, 0));
        MapPoint b = new MapPoint("pt-b", new Position(1, 0));
        Border ab = new Border("bd-1", "pt-a", "pt-b", new Position[0]);
        Border toNowhere = new Border("bd-2", "pt-a", "pt-zzz", new Position[0]);
        Assert.Throws<ArgumentException>(() => new BorderGraph(new[] { a, a }, new Border[0]));
        Assert.Throws<ArgumentException>(() => new BorderGraph(new[] { a, b }, new[] { ab, ab }));
        Assert.Throws<ArgumentException>(() => new BorderGraph(new[] { a, b }, new[] { toNowhere }));
    }

    [Fact]
    public void Points_and_borders_are_listed_in_ID_order()
    {
        BorderGraph graph = new BorderGraph(
            new[] { new MapPoint("pt-b", new Position(5, 0)), new MapPoint("pt-a", new Position(0, 0)) },
            new Border[0]);
        Assert.Equal("pt-a", graph.Points[0].Id);
        Assert.Equal("pt-b", graph.Points[1].Id);
    }

    [Fact]
    public void Nothing_near_means_no_snap()
    {
        SnapTarget target = Island().FindSnapTarget(new Position(5, 5), Snap);
        Assert.Equal(SnapKind.None, target.Kind);
        Assert.Equal(new Position(5, 5), target.Where);
    }

    [Fact]
    public void A_nearby_junction_wins_over_a_nearer_border()
    {
        // (0.6, 0.1) is 0.1 from the coast but 0.61 from the junction: the junction wins.
        SnapTarget target = Island().FindSnapTarget(new Position(0.6, 0.1), Snap);
        Assert.Equal(SnapKind.Point, target.Kind);
        Assert.Equal("pt-a", target.PointId);
        Assert.Equal(new Position(0, 0), target.Where);
    }

    [Fact]
    public void Near_a_border_the_snap_lands_on_its_closest_point()
    {
        SnapTarget target = Island().FindSnapTarget(new Position(10.4, 6), Snap);
        Assert.Equal(SnapKind.Border, target.Kind);
        Assert.Equal("bd-coast", target.BorderId);
        Assert.Equal(new Position(10, 6), target.Where);
    }

    [Fact]
    public void Between_two_equally_near_junctions_the_smaller_ID_wins()
    {
        BorderGraph graph = new BorderGraph(
            new[] { new MapPoint("pt-b", new Position(1, 0)), new MapPoint("pt-a", new Position(-1, 0)) },
            new Border[0]);
        Assert.Equal("pt-a", graph.FindSnapTarget(new Position(0, 0), 2).PointId);
    }
}
