// LargeMapSpeedTests.cs
//
// WHAT: a rough speed check on a map the size the project owner plans (about 5,000
// provinces): 5,184 junctions and 10,224 borders of 100 bends each, then a
// long line of 300 positions drawn right across it.
//
// WHY: the independent review measured 31 seconds for this case in the first
// version (every border segment was compared with every new segment). The
// limit below is generous on purpose, so a slow test computer does not fail
// it; it only catches a return of that kind of slowness. Precise speed
// measurements are planned for step 3.
//
// WHY THE BEST OF THREE TRIES: the time is wall-clock time, and on shared
// CI computers other test assemblies run at the same time. The line takes
// about 2 seconds alone, but a busy Windows runner measured 5.3 to 8
// seconds in 5 of about 140 runs of the main branch, failing the test
// although nothing was slower. Taking the fastest of up to three tries,
// each on a freshly built map, removes that noise (the usual way to time
// code on a noisy computer), while the slowness this test guards against
// (31 seconds) would fail all three.

using System;
using System.Collections.Generic;
using System.Diagnostics;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class LargeMapSpeedTests
{
    [Fact]
    public void A_long_line_across_a_large_map_is_added_in_reasonable_time()
    {
        // Waits for any other speed test to finish (SpeedTestLock.cs).
        using IDisposable speedLock = SpeedTestLock.Take();
        long fastest = long.MaxValue;
        for (int attempt = 0; attempt < 3 && fastest >= LimitInMilliseconds; attempt++)
        {
            fastest = Math.Min(fastest, TimeOneLine());
        }

        Assert.True(fastest < LimitInMilliseconds, $"Took {fastest} ms at best of three tries");
    }

    private const long LimitInMilliseconds = 5000;

    // Builds the map, draws the line across it, checks the result and gives the time the line took.
    private static long TimeOneLine()
    {
        BorderGraph graph = BuildLargeMap(72);
        Assert.Equal(10224, graph.BorderCount);

        List<Position> line = new List<Position>();
        for (int i = 0; i < 300; i++)
        {
            // A diagonal with a small wave, from one corner to the other.
            double along = i * 71.0 * 10 / 299;
            line.Add(new Position(along + 0.3, along + 2.1 + (i % 2) * 0.4));
        }

        Stopwatch watch = Stopwatch.StartNew();
        AddLineResult result = graph.AddLine(line, 0.2);
        watch.Stop();

        Assert.False(result.WasRefused);
        Assert.True(result.AddedBorderIds.Count > 100);
        return watch.ElapsedMilliseconds;
    }

    // A square grid of junctions 10 units apart, with a wavy border between
    // each pair of neighbours (100 inner positions each).
    private static BorderGraph BuildLargeMap(int size)
    {
        List<MapPoint> points = new List<MapPoint>();
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                points.Add(new MapPoint($"pt-{row}-{column}", new Position(column * 10, row * 10)));
            }
        }

        List<Border> borders = new List<Border>();
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                if (column + 1 < size)
                {
                    borders.Add(Wavy($"bd-h-{row}-{column}", $"pt-{row}-{column}", $"pt-{row}-{column + 1}", column * 10, row * 10, true));
                }

                if (row + 1 < size)
                {
                    borders.Add(Wavy($"bd-v-{row}-{column}", $"pt-{row}-{column}", $"pt-{row + 1}-{column}", column * 10, row * 10, false));
                }
            }
        }

        return new BorderGraph(points, borders);
    }

    private static Border Wavy(string id, string startId, string endId, double x, double y, bool horizontal)
    {
        List<Position> inner = new List<Position>();
        for (int k = 1; k <= 100; k++)
        {
            double along = k * 10.0 / 101;
            // Zigzag only away from the ends, so that two borders leaving the
            // same junction never touch (the map must be clean to start with).
            double aside = k >= 5 && k <= 95 ? (k % 2) * 0.3 : 0;
            inner.Add(horizontal ? new Position(x + along, y + aside) : new Position(x + aside, y + along));
        }

        return new Border(id, startId, endId, inner);
    }
}
