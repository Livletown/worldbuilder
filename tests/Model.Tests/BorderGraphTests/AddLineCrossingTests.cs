// AddLineCrossingTests.cs
//
// WHAT: checks that a new line is cut, and cuts the borders it meets,
// exactly where they cross: plus shapes, T shapes, zigzags, crossings at
// existing vertices and junctions, loops and figure 8s. Every test also runs
// the full network checks (GraphChecks.cs) after each line.

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class AddLineCrossingTests
{
    [Fact]
    public void A_line_in_an_empty_map_becomes_one_border_with_two_points()
    {
        BorderGraph graph = new BorderGraph();
        AddLineResult result = Draw(graph, 0, 0, 5, 2, 10, 0);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(2, graph.PointCount);
        Assert.Single(graph.Borders[0].InnerLine);
        Assert.Single(result.AddedBorderIds);
        Assert.Equal(2, result.AddedPointIds.Count);
        Assert.Empty(result.ChangedBorderIds);
    }

    [Fact]
    public void Two_crossing_lines_make_a_plus_with_a_junction_of_degree_4()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        AddLineResult result = Draw(graph, 5, 0, 5, 10);
        Assert.Equal(4, graph.BorderCount);
        Assert.Equal(5, graph.PointCount);
        Assert.Equal(4, DegreeAt(graph, 5, 5));
        Assert.Equal(3, result.AddedBorderIds.Count);   // two new halves + second half of the old border
        Assert.Single(result.ChangedBorderIds);         // the old border's first half keeps its ID
        Assert.Equal(3, result.AddedPointIds.Count);    // the crossing and the two new ends
    }

    [Fact]
    public void A_split_border_keeps_its_ID_and_its_extra_fields_on_every_piece()
    {
        ExtraFields extras = new ExtraFields(new[] { new System.Collections.Generic.KeyValuePair<string, string>("elevation", "12") });
        BorderGraph graph = new BorderGraph(
            new[] { new MapPoint("pt-a", new Position(0, 5)), new MapPoint("pt-b", new Position(10, 5)) },
            new[] { new Border("bd-old", "pt-a", "pt-b", new Position[0], extras) });
        Draw(graph, 5, 0, 5, 10);
        Assert.True(graph.HasBorder("bd-old"));
        Assert.Equal("pt-a", graph.GetBorder("bd-old").StartPointId);
        int withExtras = 0;
        foreach (Border border in graph.Borders)
        {
            if (border.Extras.TryGet("elevation", out string value) && value == "12")
            {
                withExtras++;
            }
        }

        Assert.Equal(2, withExtras);
    }

    [Fact]
    public void A_line_ending_exactly_on_a_border_makes_a_T_junction()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 5);
        Assert.Equal(3, graph.BorderCount);
        Assert.Equal(3, DegreeAt(graph, 5, 5));
    }

    [Fact]
    public void A_zigzag_across_a_border_cuts_both_at_every_crossing()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 20, 5);
        Draw(graph, 1, 0, 3, 10, 5, 0, 7, 10, 9, 0);
        Assert.Equal(10, graph.BorderCount);   // old border in 5 pieces, new line in 5
        Assert.Equal(8, graph.PointCount);     // 2 old ends, 2 new ends, 4 crossings
    }

    [Fact]
    public void A_crossing_at_a_bend_of_a_border_uses_that_bend_as_the_junction()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 5, 5, 10, 0);
        Draw(graph, 5, 0, 5, 10);
        Assert.Equal(4, DegreeAt(graph, 5, 5));
        Assert.Equal(4, graph.BorderCount);
    }

    [Fact]
    public void A_line_through_an_existing_junction_reuses_it()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 10);
        Draw(graph, 0, 0, 10, 10);
        Assert.Equal(6, DegreeAt(graph, 5, 5));
        Assert.Equal(7, graph.PointCount);
        Assert.Equal(6, graph.BorderCount);
    }

    [Fact]
    public void A_line_passing_just_beside_a_junction_snaps_to_it()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 10);
        Draw(graph, 0.5, 0, 10.5, 10);         // passes 0.35 units from (5, 5)
        Assert.Equal(6, DegreeAt(graph, 5, 5));
        Assert.Equal(7, graph.PointCount);
    }

    [Fact]
    public void A_crossing_at_a_very_flat_angle_is_found_once()
    {
        BorderGraph graph = new BorderGraph();
        graph.AddLine(Line(0, 0, 1000, 1), 0.001);
        graph.AddLine(Line(0, 1, 1000, 0), 0.001);
        GraphChecks.AssertClean(graph, 0.001);
        Assert.Equal(4, graph.BorderCount);
        Assert.Equal(5, graph.PointCount);
    }

    [Fact]
    public void A_line_drawn_back_to_its_start_becomes_one_loop()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 10, 0, 10, 10, 0, 10, 0.3, 0.2);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(1, graph.PointCount);
        Assert.True(graph.Borders[0].IsLoop);
        Assert.Equal(3, graph.Borders[0].InnerLine.Count);
    }

    [Fact]
    public void A_figure_8_becomes_two_loops_meeting_at_the_crossing()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 10, 10, 10, 0, 0, 10, 0, 0);
        Assert.Equal(2, graph.BorderCount);
        Assert.Equal(1, graph.PointCount);
        Assert.Equal(4, DegreeAt(graph, 5, 5));
        Assert.True(graph.Borders[0].IsLoop);
        Assert.True(graph.Borders[1].IsLoop);
    }

    [Fact]
    public void A_line_ending_on_its_own_start_side_makes_a_6_shape()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 0, 10, 10, 10, 10, 5, 0.4, 5);
        Assert.Equal(2, graph.BorderCount);    // the tail and the loop
        Assert.Equal(2, graph.PointCount);
        Assert.Equal(3, DegreeAt(graph, 0, 5));
    }

    [Fact]
    public void A_line_across_an_island_cuts_its_coast_twice()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 10, 0, 10, 10, 0, 10, 0, 0);
        Draw(graph, -5, 5, 15, 5);
        Assert.Equal(6, graph.BorderCount);    // coast in 3 pieces (its own point stays), line in 3
        Assert.Equal(5, graph.PointCount);
        Assert.Equal(4, DegreeAt(graph, 0, 5));
        Assert.Equal(4, DegreeAt(graph, 10, 5));
    }

    [Fact]
    public void A_curve_drawn_with_many_close_points_does_not_snap_to_itself()
    {
        BorderGraph graph = new BorderGraph();
        double[] xy = new double[202];
        for (int i = 0; i <= 100; i++)
        {
            xy[2 * i] = i * 0.2;                          // points 0.2 apart, snap distance 1
            xy[2 * i + 1] = (i % 2) * 0.1;
        }

        Draw(graph, xy);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(2, graph.PointCount);
    }
}
