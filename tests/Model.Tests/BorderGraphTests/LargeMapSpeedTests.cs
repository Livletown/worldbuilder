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
// The limit was 5 seconds until version 0.17.0. The release build of
// 0.17.0 failed on one of GitHub's macOS machines because this test took
// 5.2 seconds there, although this code had not changed since 0.13.1 and
// the same test had passed for every earlier release. GitHub's shared
// machines are sometimes much slower than usual, so the limit is now
// 15 seconds: still half of the 31 seconds this test is meant to catch.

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
        Assert.True(watch.ElapsedMilliseconds < 15000, $"Took {watch.ElapsedMilliseconds} ms");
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
