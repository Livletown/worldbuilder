// IslandPlanner.cs
//
// WHAT: plans one island or a group of islands round a centre: where each
// island goes, its outline (IslandShaper.cs), and how many provinces it
// gets. The map is only read, never changed.
//
// HOW:
//  1. The main island sits on the centre with the chosen size.
//  2. Each other island of a group is smaller (20 to 60 % of the main
//     size) and placed at a random direction and distance round the main
//     one. A place is tried again (up to 30 times) while the island's
//     circle would touch an island already placed, so islands of a group
//     never touch each other. The more islands, the wider the group spreads.
//  3. An island is left out when its outline crosses an existing border
//     or holds an existing junction inside it: it would cut or swallow
//     land that is already on the map. The plan counts them (LeftOut).
//  4. The wished number of provinces is shared out by area (the largest
//     remainder method, as used to share seats in an assembly): each
//     island gets its share, at least 1.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Islands;

/// <summary>Plans islands (see the file header).</summary>
public static class IslandPlanner
{
    // How many places are tried for each smaller island of a group.
    private const int PlaceAttempts = 30;

    /// <summary>Plans islands round a centre.</summary>
    /// <param name="map">The map (only read).</param>
    /// <param name="centre">The main island's centre, in map units.</param>
    /// <param name="settings">The settings (checked first).</param>
    /// <param name="snapDistance">The pen's snap distance at the current zoom, in map units, above 0.</param>
    /// <returns>The plan; it can hold no island at all when every one was left out.</returns>
    /// <exception cref="ArgumentException">A setting out of range (the message says which).</exception>
    public static IslandPlan Plan(ProvinceMap map, Position centre, IslandSettings settings, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Check();
        if (!(snapDistance > 0))
        {
            throw new ArgumentException("The snap distance must be above 0.", nameof(snapDistance));
        }

        SeededRandom random = new SeededRandom(settings.Seed, 40);
        List<Circle> placed = new List<Circle>();
        List<IReadOnlyList<Position>> kept = new List<IReadOnlyList<Position>>();
        int leftOut = 0;
        for (int island = 0; island < settings.IslandCount; island++)
        {
            List<Position>? outline = island == 0
                ? MakeMain(centre, settings, random, placed)
                : MakeSmaller(centre, settings, random, placed);
            if (outline == null)
            {
                leftOut++;
            }
            else if (FitsOnMap(map, outline, snapDistance))
            {
                kept.Add(outline);
            }
            else
            {
                leftOut++;
            }
        }

        return new IslandPlan(kept, ShareProvinces(kept, settings.Provinces), leftOut, settings, snapDistance);
    }

    private static List<Position> MakeMain(Position centre, IslandSettings settings, SeededRandom random, List<Circle> placed)
    {
        List<Position> outline = IslandShaper.Make(centre, settings.Radius, settings, random);
        placed.Add(new Circle(centre, IslandShaper.ReachOf(centre, outline)));
        return outline;
    }

    // A smaller island of the group, or null when no free place was found.
    private static List<Position>? MakeSmaller(Position centre, IslandSettings settings, SeededRandom random, List<Circle> placed)
    {
        // The group spreads wider when it has more islands, so they fit.
        double spread = settings.Radius * (1.6 + 0.6 * Math.Sqrt(settings.IslandCount));
        for (int attempt = 0; attempt < PlaceAttempts; attempt++)
        {
            double radius = settings.Radius * random.NextBetween(0.2, 0.6);
            double angle = random.NextBetween(0, 2 * PlainMath.Pi);
            double distance = random.NextBetween(settings.Radius * 1.2, spread);
            Position where = new Position(
                centre.X + distance * PlainMath.Cosine(angle),
                centre.Y + distance * PlainMath.Sine(angle));
            List<Position> outline = IslandShaper.Make(where, radius, settings, random);
            Circle circle = new Circle(where, IslandShaper.ReachOf(where, outline));
            if (!TouchesAny(circle, placed, settings.Radius * 0.15))
            {
                placed.Add(circle);
                return outline;
            }
        }

        return null;
    }

    private static bool TouchesAny(Circle circle, List<Circle> placed, double gap)
    {
        foreach (Circle other in placed)
        {
            if (SegmentMath.Distance(circle.Centre, other.Centre) < circle.Reach + other.Reach + gap)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when an island's outline crosses no border, holds no junction
    /// inside it and keeps the snap distance away from every border (the
    /// check used for each planned island; AddIslandsCommand uses it again
    /// for islands of later groups, which earlier groups may now cover).
    /// </summary>
    /// <param name="map">The map (only read).</param>
    /// <param name="outline">The closed outline.</param>
    /// <param name="snapDistance">The pen's snap distance, in map units.</param>
    /// <returns>True when it fits.</returns>
    public static bool FitsOnMap(ProvinceMap map, IReadOnlyList<Position> outline, double snapDistance)
    {
        // The two ends of a closed outline are the same position, so no
        // crossing is "at an end": a tolerance of 0 counts every crossing.
        if (BorderCrossingCounter.Count(map, outline, 0) > 0)
        {
            return false;
        }

        BoundingBox box = BoundingBox.Around(outline);
        BoundingBox nearBox = new BoundingBox(box.MinX - snapDistance, box.MinY - snapDistance, box.MaxX + snapDistance, box.MaxY + snapDistance);
        List<IReadOnlyList<Position>> rings = new List<IReadOnlyList<Position>> { outline };
        foreach (MapPoint point in map.Points)
        {
            if (box.Contains(point.Position) && PolygonMath.Contains(rings, point.Position))
            {
                return false;
            }
        }

        // A coast closer than the snap distance to a border would be glued to it.
        foreach (Border border in map.Borders)
        {
            List<Position> line = map.FullLine(border);
            if (!BoundingBox.Around(line).Touches(nearBox))
            {
                continue;
            }

            foreach (Position position in outline)
            {
                if (SegmentMath.DistanceToLine(position, line) <= snapDistance)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>Shares the provinces out between islands by area (largest remainder), at least 1 each.</summary>
    /// <param name="outlines">The islands.</param>
    /// <param name="total">The wished number of provinces in all.</param>
    /// <returns>One count per island. Example: areas 3 and 1 with 8 provinces give 6 and 2.</returns>
    public static List<int> ShareProvinces(IReadOnlyList<IReadOnlyList<Position>> outlines, int total)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        List<int> counts = new List<int>();
        if (outlines.Count == 0)
        {
            return counts;
        }

        double[] areas = new double[outlines.Count];
        double sum = 0;
        for (int i = 0; i < outlines.Count; i++)
        {
            areas[i] = Math.Abs(PolygonMath.TwiceSignedArea(outlines[i])) / 2;
            sum += areas[i];
        }

        // Whole shares first, then one more for the largest remainders.
        double[] remainders = new double[outlines.Count];
        int given = 0;
        for (int i = 0; i < outlines.Count; i++)
        {
            double exact = sum > 0 ? total * areas[i] / sum : (double)total / outlines.Count;
            int whole = (int)Math.Floor(exact);
            counts.Add(whole);
            remainders[i] = exact - whole;
            given += whole;
        }

        while (given < total)
        {
            int best = 0;
            for (int i = 1; i < remainders.Length; i++)
            {
                // Ties go to the first island (the main one): no random choice.
                if (remainders[i] > remainders[best])
                {
                    best = i;
                }
            }

            counts[best]++;
            remainders[best] = -1;
            given++;
        }

        for (int i = 0; i < counts.Count; i++)
        {
            counts[i] = Math.Max(counts[i], 1);
        }

        return counts;
    }

    // A circle that holds a whole island.
    private readonly record struct Circle(Position Centre, double Reach);
}
