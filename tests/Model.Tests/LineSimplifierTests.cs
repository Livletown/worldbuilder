// LineSimplifierTests.cs
//
// WHAT: checks the border simplification used for zoomed-out views.
// WHY: if simplification moved a line by more than its tolerance, borders
// would visibly jump while zooming; if it dropped the ends, neighbouring
// provinces would no longer meet.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests;

/// <summary>Tests of LineSimplifier (Douglas-Peucker).</summary>
public sealed class LineSimplifierTests
{
    [Fact]
    public void Nearly_straight_line_keeps_only_its_ends()
    {
        List<Position> line = new List<Position> { new(0, 0), new(5, 0.1), new(10, 0) };
        List<Position> result = LineSimplifier.Simplify(line, 1);
        Assert.Equal(new[] { new Position(0, 0), new Position(10, 0) }, result);
    }

    [Fact]
    public void Corner_farther_than_the_tolerance_is_kept()
    {
        List<Position> line = new List<Position> { new(0, 0), new(5, 3), new(10, 0) };
        Assert.Equal(3, LineSimplifier.Simplify(line, 1).Count);
    }

    [Fact]
    public void Tolerance_zero_keeps_every_bend()
    {
        List<Position> line = Zigzag(50, 0.01);
        Assert.Equal(line.Count, LineSimplifier.Simplify(line, 0).Count);
    }

    [Fact]
    public void Every_dropped_position_stays_within_the_tolerance()
    {
        Random random = new Random(7);
        for (int round = 0; round < 50; round++)
        {
            List<Position> line = new List<Position>();
            double x = 0;
            for (int i = 0; i < 200; i++)
            {
                x += random.NextDouble();
                line.Add(new Position(x, random.NextDouble() * 5));
            }

            double tolerance = random.NextDouble() * 3;
            List<Position> result = LineSimplifier.Simplify(line, tolerance);
            Assert.Equal(line[0], result[0]);
            Assert.Equal(line[^1], result[^1]);
            AssertWithin(line, result, tolerance);
        }
    }

    [Fact]
    public void Closed_line_keeps_at_least_three_distinct_positions()
    {
        // A small circle-like loop, simplified with a huge tolerance.
        List<Position> loop = new List<Position>
        {
            new(0, 0), new(4, 1), new(5, 5), new(1, 4), new(0, 0),
        };
        List<Position> result = LineSimplifier.Simplify(loop, 1000);
        Assert.Equal(loop[0], result[0]);
        Assert.Equal(loop[0], result[^1]);
        Assert.Equal(4, result.Count);
    }

    [Fact]
    public void Same_input_gives_the_same_output()
    {
        List<Position> line = Zigzag(300, 0.7);
        Assert.Equal(LineSimplifier.Simplify(line, 0.5), LineSimplifier.Simplify(line, 0.5));
    }

    [Fact]
    public void Bad_arguments_are_refused()
    {
        Assert.Throws<ArgumentException>(() => LineSimplifier.Simplify(new[] { new Position(0, 0) }, 1));
        Assert.Throws<ArgumentException>(() => LineSimplifier.Simplify(new[] { new Position(0, 0), new Position(1, 1) }, -1));
    }

    [Fact]
    public void Squared_distance_to_segment_is_exact_on_simple_cases()
    {
        Assert.Equal(9, LineSimplifier.SquaredDistanceToSegment(new Position(5, 3), new Position(0, 0), new Position(10, 0)));
        // Beyond the end: distance to the end point (3, 4 from (10, 0) gives 25).
        Assert.Equal(25, LineSimplifier.SquaredDistanceToSegment(new Position(13, 4), new Position(0, 0), new Position(10, 0)));
        // A segment of length 0 is a point.
        Assert.Equal(2, LineSimplifier.SquaredDistanceToSegment(new Position(1, 1), new Position(0, 0), new Position(0, 0)));
    }

    private static List<Position> Zigzag(int count, double height)
    {
        List<Position> line = new List<Position>();
        for (int i = 0; i < count; i++)
        {
            line.Add(new Position(i, (i % 2) * height));
        }

        return line;
    }

    // Each original position lies within the tolerance of the simplified line.
    private static void AssertWithin(List<Position> original, List<Position> simplified, double tolerance)
    {
        foreach (Position p in original)
        {
            double best = double.MaxValue;
            for (int i = 0; i + 1 < simplified.Count; i++)
            {
                best = Math.Min(best, LineSimplifier.SquaredDistanceToSegment(p, simplified[i], simplified[i + 1]));
            }

            Assert.True(best <= (tolerance * tolerance) + 1e-9, $"{p} is {Math.Sqrt(best)} away (tolerance {tolerance})");
        }
    }
}
