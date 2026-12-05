// AddLineStressTests.cs
//
// WHAT: draws many lines in a row (random ones, a grid, a star, lines on top
// of each other) and checks the whole network after every single line.
//
// WHY: hand-written tests only cover the cases someone thought of. Rounding
// bugs hide in the cases nobody thought of, so these tests draw hundreds of
// lines, many of them meeting at awkward angles or exactly on existing
// points. The random lines come from fixed seeds, so a failure can be
// repeated exactly.

using System;

using Worldbuilder.Model.Geometry;
using Xunit;

using static Worldbuilder.Model.Tests.BorderGraphTests.Shapes;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class AddLineStressTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void Random_lines_always_leave_a_clean_network(int seed)
    {
        Random random = new Random(seed);
        BorderGraph graph = new BorderGraph();
        for (int n = 0; n < 25; n++)
        {
            int count = random.Next(2, 7);
            double[] xy = new double[2 * count];
            for (int i = 0; i < xy.Length; i++)
            {
                xy[i] = random.NextDouble() * 100;
            }

            graph.AddLine(Line(xy), 0.5);
            GraphChecks.AssertClean(graph, 0.5);
        }
    }

    [Theory]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    public void Random_lines_on_whole_numbers_with_exact_overlaps_leave_a_clean_network(int seed)
    {
        // Whole-number positions on a small board: lines often pass exactly
        // through existing points or run exactly along existing borders.
        Random random = new Random(seed);
        BorderGraph graph = new BorderGraph();
        for (int n = 0; n < 30; n++)
        {
            int count = random.Next(2, 5);
            double[] xy = new double[2 * count];
            for (int i = 0; i < xy.Length; i++)
            {
                xy[i] = random.Next(0, 9) * 2;
            }

            graph.AddLine(Line(xy), 0.25);
            GraphChecks.AssertClean(graph, 0.25);
        }
    }

    [Fact]
    public void A_grid_of_lines_gives_every_crossing_exactly_once()
    {
        BorderGraph graph = new BorderGraph();
        for (int k = 0; k <= 10; k++)
        {
            graph.AddLine(Line(0, k, 10, k), 0.1);
        }

        for (int k = 0; k <= 10; k++)
        {
            graph.AddLine(Line(k, 0, k, 10), 0.1);
        }

        GraphChecks.AssertClean(graph, 0.1);
        Assert.Equal(121, graph.PointCount);   // 11 x 11 crossings
        Assert.Equal(220, graph.BorderCount);  // 11 lines x 10 pieces, twice
        Assert.Equal(4, DegreeAt(graph, 5, 5));
        Assert.Equal(2, DegreeAt(graph, 0, 0));
    }

    [Fact]
    public void A_star_of_lines_through_one_point_meets_at_one_junction()
    {
        BorderGraph graph = new BorderGraph();
        int[][] directions =
        {
            new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 }, new[] { 1, -1 },
            new[] { 2, 1 }, new[] { 1, 2 }, new[] { 2, -1 }, new[] { 1, -2 },
        };
        foreach (int[] d in directions)
        {
            graph.AddLine(Line(50 - 20 * d[0], 50 - 20 * d[1], 50 + 20 * d[0], 50 + 20 * d[1]), 0.5);
            GraphChecks.AssertClean(graph, 0.5);
        }

        Assert.Equal(16, DegreeAt(graph, 50, 50));
        Assert.Equal(17, graph.PointCount);
    }

    [Fact]
    public void A_line_crossing_many_parallel_borders_meets_each_once()
    {
        BorderGraph graph = new BorderGraph();
        for (int k = 0; k < 20; k++)
        {
            graph.AddLine(Line(0, k * 3, 100, k * 3 + 1), 0.5);
        }

        graph.AddLine(Line(37, -5, 41, 70), 0.5);
        GraphChecks.AssertClean(graph, 0.5);
        Assert.Equal(20 * 2 + 21, graph.BorderCount);
        Assert.Equal(40 + 20 + 2, graph.PointCount);
    }
}
