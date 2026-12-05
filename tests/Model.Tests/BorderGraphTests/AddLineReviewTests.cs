// AddLineReviewTests.cs
//
// WHAT: tests added after the independent review of step 2a: very dense
// drawings, the same drawing giving the same network every time, lines that
// double back on themselves ("spikes"), and the report after a border was
// cut and joined back.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class AddLineReviewTests
{
    // The reviewer's whole-number drawing that left an overlap about 3 times in 100.
    private static readonly double[][] ReviewerGrid =
    {
        new double[] { 5, 3, 2, 0, 0, 4, 2, 2 }, new double[] { 1, 3, 2, 3, 4, 3, 3, 2 }, new double[] { 3, 1, 3, 3 },
        new double[] { 2, 4, 0, 1, 4, 3, 3, 4 }, new double[] { 3, 3, 1, 5, 5, 1, 0, 1 }, new double[] { 4, 3, 4, 1, 0, 4, 4, 1 },
        new double[] { 5, 2, 0, 5, 3, 0 }, new double[] { 0, 4, 3, 2, 0, 5 }, new double[] { 2, 3, 2, 4 },
        new double[] { 0, 0, 3, 3, 2, 1, 2, 1 }, new double[] { 4, 0, 0, 2, 4, 3 }, new double[] { 4, 5, 2, 0, 3, 2, 3, 5 },
    };

    [Theory]
    [InlineData(17)]
    [InlineData(29)]
    [InlineData(31)]
    [InlineData(43)]
    public void Dense_tangles_of_long_lines_leave_a_clean_network(int seed)
    {
        // Lines of up to 30 positions crammed into a 20 x 20 square.
        Random random = new Random(seed);
        BorderGraph graph = new BorderGraph();
        for (int n = 0; n < 12; n++)
        {
            int count = random.Next(2, 31);
            double[] xy = new double[2 * count];
            for (int i = 0; i < xy.Length; i++)
            {
                xy[i] = random.NextDouble() * 20;
            }

            graph.AddLine(Line(xy), 0.5);
            GraphChecks.AssertClean(graph, 0.5);
        }
    }

    [Fact]
    public void The_reviewers_whole_number_drawing_stays_clean_every_time()
    {
        for (int run = 0; run < 30; run++)
        {
            BorderGraph graph = new BorderGraph();
            foreach (double[] xy in ReviewerGrid)
            {
                graph.AddLine(Line(xy), 0.5);
                GraphChecks.AssertClean(graph, 0.5);
            }
        }
    }

    [Fact]
    public void The_same_drawing_always_gives_the_same_network()
    {
        // IDs are random, so the drawing is repeated many times and the
        // shapes (not the IDs) are compared.
        string? first = null;
        for (int run = 0; run < 30; run++)
        {
            BorderGraph graph = new BorderGraph();
            foreach (double[] xy in ReviewerGrid)
            {
                graph.AddLine(Line(xy), 0.5);
            }

            string shapes = ShapesOf(graph);
            first ??= shapes;
            Assert.Equal(first, shapes);
        }
    }

    [Fact]
    public void A_line_doubling_back_halfway_keeps_its_far_end()
    {
        BorderGraph graph = new BorderGraph();
        // The way back from 10 to 5 runs over the way out, so one border from
        // 0 to 10 remains (with a bend at 5 where the turn was found).
        Draw(graph, 0, 0, 10, 0, 5, 0);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(2, graph.PointCount);
        Assert.Equal(1, DegreeAt(graph, 10, 0));
        Assert.Equal(1, DegreeAt(graph, 0, 0));
    }

    [Fact]
    public void A_line_going_out_and_straight_back_becomes_one_border()
    {
        BorderGraph graph = new BorderGraph();
        Draw(graph, 0, 0, 10, 0, 0, 0);
        Assert.Equal(1, graph.BorderCount);
        Assert.Equal(2, graph.PointCount);
    }

    [Fact]
    public void Tracing_beside_a_border_reports_only_that_border_as_changed()
    {
        BorderGraph graph = new BorderGraph();
        AddLineResult first = Draw(graph, 0, 5, 10, 5);
        AddLineResult second = Draw(graph, 0, 5.3, 4, 5.3, 7, 5.3, 10, 5.3);
        Assert.Empty(second.AddedBorderIds);
        Assert.Empty(second.RemovedBorderIds);
        Assert.Empty(second.AddedPointIds);
        Assert.Equal(first.AddedBorderIds, second.ChangedBorderIds);  // it gained bends on the same straight line
        Assert.False(second.WasRefused);
    }

    [Fact]
    public void A_line_that_cannot_be_added_cleanly_is_refused_and_changes_nothing()
    {
        // A very dense random drawing (lines of up to 30 positions in a
        // 20 x 20 square, snap distance 0.5) whose 6th line is known to be
        // refused: snapping keeps creating new crossings (see LineAdder.cs, step 4b).
        Random random = new Random(305);
        BorderGraph graph = new BorderGraph();
        bool sawRefusal = false;
        for (int n = 0; n < 12; n++)
        {
            int count = random.Next(2, 31);
            double[] xy = new double[2 * count];
            for (int i = 0; i < xy.Length; i++)
            {
                xy[i] = random.NextDouble() * 20;
            }

            string before = ShapesOf(graph);
            AddLineResult result = graph.AddLine(Line(xy), 0.5);
            if (result.WasRefused)
            {
                sawRefusal = true;
                Assert.Equal(before, ShapesOf(graph));
                Assert.Empty(result.AddedBorderIds);
                Assert.Empty(result.AddedPointIds);
            }

            GraphChecks.AssertClean(graph, 0.5);
        }

        Assert.True(sawRefusal);
    }

    // Every border as text, without IDs, sorted: two graphs with the same
    // shapes give the same text.
    private static string ShapesOf(BorderGraph graph)
    {
        List<string> lines = new List<string>();
        foreach (Border border in graph.Borders)
        {
            lines.Add(string.Join(";", graph.FullLine(border)));
        }

        lines.Sort(string.CompareOrdinal);
        return string.Join("\n", lines);
    }
}
