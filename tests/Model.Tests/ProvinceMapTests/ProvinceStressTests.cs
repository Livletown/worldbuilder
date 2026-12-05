// ProvinceStressTests.cs
//
// WHAT: many random lines drawn on a ProvinceMap, with every rule of
// ProvinceChecks checked after each line; random merges; and a speed check
// on a map of about 5,000 provinces.
//
// WHY: hand-made cases only cover the situations someone thought of. Random
// drawings find the others. The random generator is started from fixed
// numbers, so a failure can be reproduced exactly.

using System;
using System.Collections.Generic;
using System.Diagnostics;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Tests.Shared;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ProvinceStressTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Random_lines_keep_every_area_a_province(int seed)
    {
        Random random = new Random(seed);
        ProvinceMap map = Square(100);
        for (int n = 0; n < 25; n++)
        {
            ProvinceChanges changes = map.AddLine(RandomLine(random), 1);
            AssertConsistent(map, 1, true);
            if (!changes.WasRefused)
            {
                AssertReportMatches(map, changes);
            }
        }

        Assert.True(map.ProvinceCount > 10);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Random_merges_keep_the_map_consistent(int seed)
    {
        Random random = new Random(seed);
        ProvinceMap map = Square(100);
        for (int n = 0; n < 15; n++)
        {
            map.AddLine(RandomLine(random), 1);
        }

        double totalArea = TotalArea(map);
        for (int n = 0; n < 40 && map.ProvinceCount > 1; n++)
        {
            // Merge a random province with the province across one of its borders.
            IReadOnlyList<Province> provinces = map.Provinces;
            Province chosen = provinces[random.Next(provinces.Count)];
            BorderStep side = chosen.Rings[0].Steps[random.Next(chosen.Rings[0].Steps.Count)];
            string? neighbour = map.ProvinceOnLeftOf(new BorderStep(side.BorderId, !side.Reversed));
            if (neighbour == null)
            {
                continue;
            }

            ProvinceChanges changes = map.MergeProvinces(chosen.Id, neighbour);
            Assert.False(changes.WasRefused);
            AssertConsistent(map, 1, true);
            Assert.Equal(totalArea, TotalArea(map), 6);
        }
    }

    [Fact]
    public void Drawing_on_a_map_of_5000_provinces_is_fast_enough()
    {
        // Waits for any other speed test to finish (SpeedTestLock.cs).
        using IDisposable speedLock = SpeedTestLock.Take();
        ProvinceMap map = GridMap(72);
        Assert.Equal(71 * 71, map.ProvinceCount);

        List<Position> line = new List<Position>();
        for (int i = 0; i < 300; i++)
        {
            double along = i * 71.0 * 10 / 299;
            line.Add(new Position(along + 0.3, along + 2.1 + (i % 2) * 0.4));
        }

        Stopwatch watch = Stopwatch.StartNew();
        ProvinceChanges changes = map.AddLine(line, 0.2);
        watch.Stop();

        Assert.False(changes.WasRefused);
        Assert.True(changes.AddedProvinceIds.Count > 50);
        Assert.True(watch.ElapsedMilliseconds < 5000, $"Took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Opening_a_map_of_5000_provinces_with_all_checks_is_fast_enough()
    {
        // Waits for any other speed test to finish (SpeedTestLock.cs).
        using IDisposable speedLock = SpeedTestLock.Take();
        ProvinceMap built = GridMap(72);
        Stopwatch watch = Stopwatch.StartNew();
        ProvinceMap opened = new ProvinceMap(built.Points, built.Borders, built.Provinces);
        watch.Stop();

        Assert.Equal(built.ProvinceCount, opened.ProvinceCount);
        Assert.True(watch.ElapsedMilliseconds < 10000, $"Took {watch.ElapsedMilliseconds} ms");
    }

    // Each province named in the report exists (added, changed) or not (removed).
    private static void AssertReportMatches(ProvinceMap map, ProvinceChanges changes)
    {
        foreach (string id in changes.AddedProvinceIds)
        {
            Assert.True(map.HasProvince(id));
        }

        foreach (string id in changes.ChangedProvinceIds)
        {
            Assert.True(map.HasProvince(id));
        }

        foreach (string id in changes.RemovedProvinceIds)
        {
            Assert.False(map.HasProvince(id));
        }
    }

    private static double TotalArea(ProvinceMap map)
    {
        double total = 0;
        foreach (Province province in map.Provinces)
        {
            total += Area(map, province.Id);
        }

        return total;
    }

    // A line of 2 to 6 positions, mostly inside the 100 by 100 square,
    // sometimes closed into a loop.
    private static Position[] RandomLine(Random random)
    {
        int count = random.Next(2, 7);
        List<Position> line = new List<Position>();
        for (int i = 0; i < count; i++)
        {
            line.Add(new Position(random.NextDouble() * 120 - 10, random.NextDouble() * 120 - 10));
        }

        if (count > 3 && random.Next(3) == 0)
        {
            line.Add(line[0]);
        }

        return line.ToArray();
    }

    // The same grid as the step 2a speed test (LargeMapSpeedTests), with a
    // province in every cell: (size - 1)^2 provinces.
    internal static ProvinceMap GridMap(int size)
    {
        List<MapPoint> points = new List<MapPoint>();
        List<Border> borders = new List<Border>();
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                points.Add(new MapPoint($"pt-{row}-{column}", new Position(column * 10, row * 10)));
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

        List<Province> provinces = new List<Province>();
        for (int row = 0; row + 1 < size; row++)
        {
            for (int column = 0; column + 1 < size; column++)
            {
                provinces.Add(new Province($"pv-{row}-{column}", $"Cell {row}-{column}", new[]
                {
                    new ProvinceRing(new[]
                    {
                        new BorderStep($"bd-h-{row}-{column}", false),
                        new BorderStep($"bd-v-{row}-{column + 1}", false),
                        new BorderStep($"bd-h-{row + 1}-{column}", true),
                        new BorderStep($"bd-v-{row}-{column}", true),
                    }),
                }));
            }
        }

        return new ProvinceMap(points, borders, provinces);
    }

    private static Border Wavy(string id, string startId, string endId, double x, double y, bool horizontal)
    {
        List<Position> inner = new List<Position>();
        for (int k = 1; k <= 100; k++)
        {
            double along = k * 10.0 / 101;
            double aside = k >= 5 && k <= 95 ? (k % 2) * 0.3 : 0;
            inner.Add(horizontal ? new Position(x + along, y + aside) : new Position(x + aside, y + along));
        }

        return new Border(id, startId, endId, inner);
    }
}
