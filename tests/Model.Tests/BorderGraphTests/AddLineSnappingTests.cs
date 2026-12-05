// AddLineSnappingTests.cs
//
// WHAT: checks snapping (positions closer than the snap distance become the
// same junction), lines drawn over existing borders (no doubles), and the
// refusal of invalid input.

using System;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class AddLineSnappingTests
{
    [Fact]
    public void A_line_stopping_just_short_of_a_border_is_snapped_onto_it()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 4.6);
        Assert.Equal(3, graph.BorderCount);
        Assert.Equal(3, DegreeAt(graph, 5, 5));
    }

    [Fact]
    public void A_line_overshooting_a_border_slightly_has_its_tip_cut_off()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 5.4);
        Assert.Equal(3, graph.BorderCount);
        Assert.Equal(4, graph.PointCount);
        Assert.Equal(3, DegreeAt(graph, 5, 5));
    }

    [Fact]
    public void A_line_ending_near_a_junction_joins_it_without_a_new_point()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        AddLineResult result = Draw(graph, 3, 0, 10.4, 5.3);
        Assert.Equal(2, DegreeAt(graph, 10, 5));
        Assert.Equal(3, graph.PointCount);
        Assert.Single(result.AddedPointIds);   // only the far end at (3, 0)
    }

    [Fact]
    public void A_line_ending_just_beyond_the_snap_distance_stays_apart()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 5, 0, 5, 3.9);
        Assert.Equal(2, graph.BorderCount);
        Assert.Equal(4, graph.PointCount);
    }

    [Fact]
    public void A_line_joining_two_loose_ends_snaps_at_both_ends()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 0, 10);
        Draw(graph, 10, 0, 10, 10);
        Draw(graph, 0.3, 10.2, 9.8, 9.7);
        Assert.Equal(3, graph.BorderCount);
        Assert.Equal(4, graph.PointCount);
        Assert.Equal(2, DegreeAt(graph, 0, 10));
        Assert.Equal(2, DegreeAt(graph, 10, 10));
    }

    [Fact]
    public void Drawing_the_same_line_twice_changes_nothing_the_second_time()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 4, 3, 10, 0);
        AddLineResult result = Draw(graph, 0, 0, 4, 3, 10, 0);
        Assert.True(result.ChangedNothing);
        Assert.Equal(1, graph.BorderCount);
    }

    [Fact]
    public void Drawing_a_line_backwards_over_a_border_changes_nothing()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 4, 3, 10, 0);
        AddLineResult result = Draw(graph, 10, 0, 4, 3, 0, 0);
        Assert.True(result.ChangedNothing);
    }

    [Fact]
    public void Tracing_along_a_border_then_leaving_it_adds_only_the_new_part()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        Draw(graph, 2, 5, 8, 5, 8, 0);
        Assert.Equal(3, graph.BorderCount);
        Assert.Equal(4, graph.PointCount);
        Assert.Equal(3, DegreeAt(graph, 8, 5));
    }

    [Fact]
    public void Tracing_beside_a_border_within_the_snap_distance_leaves_one_border()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 5, 10, 5);
        double[] xy = new double[22];
        for (int i = 0; i <= 10; i++)
        {
            xy[2 * i] = i;
            xy[2 * i + 1] = 5.3;
        }

        Draw(graph, xy);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(2, graph.PointCount);
        foreach (Position p in AllPositions(graph))
        {
            Assert.Equal(5, p.Y);   // the existing border did not move
        }
    }

    [Fact]
    public void A_scribble_around_an_existing_junction_changes_nothing()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 10, 0);
        AddLineResult result = Draw(graph, 0.1, 0.1, 0.3, -0.2, 0.2, 0.3);
        Assert.True(result.ChangedNothing);
        Assert.Equal(2, graph.PointCount);
    }

    [Fact]
    public void Repeated_positions_in_a_drawn_line_are_dropped()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 5, 1, 5, 1, 5, 1, 10, 0);
        Assert.Single(graph.Borders[0].InnerLine);
    }

    [Fact]
    public void A_click_without_movement_changes_nothing()
    {
        BorderGraph graph = new BorderGraph();
        AddLineResult result = graph.AddLine(Line(3, 3, 3, 3), Snap);
        Assert.True(result.ChangedNothing);
        Assert.Equal(0, graph.PointCount);
    }

    [Fact]
    public void Invalid_lines_are_refused_with_a_message()
    {
        BorderGraph graph = new BorderGraph();
        Assert.Throws<ArgumentException>(() => graph.AddLine(Line(1, 1), Snap));
        Assert.Throws<ArgumentException>(() => graph.AddLine(Line(0, 0, double.NaN, 1), Snap));
        Assert.Throws<ArgumentException>(() => graph.AddLine(Line(0, 0, double.PositiveInfinity, 1), Snap));
        Assert.Throws<ArgumentNullException>(() => graph.AddLine(null!, Snap));
        Assert.Equal(0, graph.PointCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Invalid_snap_distances_are_refused(double snapDistance)
    {
        BorderGraph graph = new BorderGraph();
        Assert.Throws<ArgumentException>(() => graph.AddLine(Line(0, 0, 1, 1), snapDistance));
        Assert.Throws<ArgumentException>(() => graph.FindSnapTarget(new Position(0, 0), snapDistance));
    }
}
