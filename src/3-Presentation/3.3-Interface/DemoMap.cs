// DemoMap.cs
//
// WHAT: builds a made-up map of many provinces: a grid of cells whose
// corners are shifted a little and whose borders wiggle, so it looks
// roughly like a real province map.
//
// WHY: until files can be opened (step 6) and drawn (step 4), the window
// needs something to show, so that panning and zooming can be tried on a
// map as large as the one planned (5,000 provinces). The renderer's speed
// tests use the same map at 5,000 and 10,000 provinces.
//
// The wiggles come from a fixed formula (a "hash" of the numbers), not
// from a random generator, so the map is the same at every start and on
// every computer. They are kept small and fade out near the corners, so
// borders never cross or touch: the map passes the model's checks.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Builds the demo map shown at start (see the file header).</summary>
public static class DemoMap
{
    /// <summary>The side of one grid cell, in map units.</summary>
    public const double CellSize = 100;

    // How far a corner may move from its grid place, and how far a border
    // may wiggle, in map units. Small enough that two borders leaving the
    // same corner stay far apart (a cell is 100 wide).
    private const double CornerShift = 15;
    private const double Wiggle = 6;

    // Positions inside each border (besides its two ends).
    private const int InnerPositions = 14;

    /// <summary>Builds a demo map of <paramref name="columns"/> x <paramref name="rows"/> provinces.</summary>
    /// <param name="columns">Provinces across, at least 1.</param>
    /// <param name="rows">Provinces down, at least 1.</param>
    /// <returns>A checked map. Example: Build(100, 50) gives 5,000 provinces.</returns>
    public static ProvinceMap Build(int columns, int rows)
    {
        if (columns < 1 || rows < 1)
        {
            throw new ArgumentException("A demo map needs at least one row and one column.");
        }

        List<MapPoint> points = new List<MapPoint>();
        List<Border> borders = new List<Border>();
        for (int row = 0; row <= rows; row++)
        {
            for (int column = 0; column <= columns; column++)
            {
                points.Add(new MapPoint(PointId(row, column), Corner(row, column)));
                if (column < columns)
                {
                    borders.Add(WigglyBorder($"bd-h-{row}-{column}", row, column, row, column + 1));
                }

                if (row < rows)
                {
                    borders.Add(WigglyBorder($"bd-v-{row}-{column}", row, column, row + 1, column));
                }
            }
        }

        List<Province> provinces = new List<Province>();
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                // Round the cell: top, right, bottom (backwards), left (backwards).
                ProvinceRing ring = new ProvinceRing(new[]
                {
                    new BorderStep($"bd-h-{row}-{column}", false),
                    new BorderStep($"bd-v-{row}-{column + 1}", false),
                    new BorderStep($"bd-h-{row + 1}-{column}", true),
                    new BorderStep($"bd-v-{row}-{column}", true),
                });
                provinces.Add(new Province($"pv-{row}-{column}", $"Province {row + 1}-{column + 1}", new[] { ring }));
            }
        }

        return new ProvinceMap(points, borders, provinces);
    }

    private static string PointId(int row, int column)
    {
        return $"pt-{row}-{column}";
    }

    // A grid corner, shifted by up to CornerShift in each direction.
    private static Position Corner(int row, int column)
    {
        double dx = CornerShift * Noise(row, column, 1);
        double dy = CornerShift * Noise(row, column, 2);
        return new Position((column * CellSize) + dx, (row * CellSize) + dy);
    }

    // A border from one corner to another, wiggling sideways. The wiggle is
    // multiplied by 4t(1-t), which is 0 at both ends (t = 0 and t = 1) and 1
    // in the middle, so it fades out near the corners.
    private static Border WigglyBorder(string id, int fromRow, int fromColumn, int toRow, int toColumn)
    {
        Position from = Corner(fromRow, fromColumn);
        Position to = Corner(toRow, toColumn);

        // The sideways direction: the border's direction turned by 90 degrees,
        // divided by the cell size (borders are about one cell long).
        double sideX = -(to.Y - from.Y) / CellSize;
        double sideY = (to.X - from.X) / CellSize;
        int seed = (fromRow * 7919) + (fromColumn * 104729) + (toRow * 31) + toColumn;

        List<Position> inner = new List<Position>();
        for (int k = 1; k <= InnerPositions; k++)
        {
            double t = k / (double)(InnerPositions + 1);
            double fade = 4 * t * (1 - t);

            // Two layers: a slow bend plus a small jitter.
            double aside = Wiggle * fade * ((0.7 * Noise(seed, 0, 3)) + (0.3 * Noise(seed, k, 4)));
            double x = from.X + (t * (to.X - from.X)) + (aside * sideX);
            double y = from.Y + (t * (to.Y - from.Y)) + (aside * sideY);
            inner.Add(new Position(x, y));
        }

        return new Border(id, PointId(fromRow, fromColumn), PointId(toRow, toColumn), inner);
    }

    // A number between -1 and 1 that depends only on (a, b, c): a small
    // integer hash (multiply, shift, mix), the same on every computer.
    private static double Noise(int a, int b, int c)
    {
        unchecked
        {
            uint h = ((uint)a * 73856093u) ^ ((uint)b * 19349663u) ^ ((uint)c * 83492791u);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return ((h % 20001) / 10000.0) - 1;
        }
    }
}
