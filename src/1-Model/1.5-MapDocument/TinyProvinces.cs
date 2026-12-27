// TinyProvinces.cs
//
// WHAT: finds the provinces that are much smaller than the others, for the
// command "Merge tiny provinces" (0.81.0).
//
// WHY: a river that cuts provinces often runs close to a border, or bends
// back over it, and cuts off slivers that nobody wanted. The project owner
// asked for a command that finds them and merges them, which he runs when he
// wants to; nothing here ever happens by itself.
//
// WHY "SMALLER THAN A SHARE OF THE TYPICAL PROVINCE": a map unit means
// something else on every map, so a fixed area would be right for one map and
// wrong for the next. The typical area is the MEDIAN: half of the provinces
// are smaller, half are larger. Unlike the average, one huge province (an
// ocean, a desert) does not change it.
// The smallest provinces, which together cover less than 2 % of the land, are
// left out before: on a small map a few rivers can leave more slivers than
// there are real provinces, and the middle one would then be a sliver.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Finds the tiny provinces of a map (see the file header). It changes nothing.</summary>
public static class TinyProvinces
{
    /// <summary>The share of the typical area proposed first, in percent.</summary>
    public const double UsualPercent = 2;

    // The smallest provinces that together cover less than this part of the land do not count for the typical area.
    private const double LeftOutPart = 0.02;

    /// <summary>
    /// The area of the province in the middle, when all are sorted by area (the
    /// median), without the very smallest ones (see the file header).
    /// </summary>
    /// <param name="map">The map.</param>
    /// <returns>The area, in square map units; 0 for a map without provinces.</returns>
    public static double TypicalArea(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        List<double> areas = new List<double>();
        double land = 0;
        foreach (Province province in map.Provinces)
        {
            double area = map.AreaOf(province.Id);
            areas.Add(area);
            land += area;
        }

        if (areas.Count == 0)
        {
            return 0;
        }

        areas.Sort();
        int leftOut = 0;
        double leftOutArea = areas[0];
        while (leftOutArea < land * LeftOutPart && leftOut < areas.Count - 1)
        {
            leftOut++;
            leftOutArea += areas[leftOut];
        }

        return areas[leftOut + ((areas.Count - leftOut) / 2)];
    }

    /// <summary>
    /// The provinces smaller than a share of the typical one, smallest first.
    /// Example: <c>TinyProvinces.Find(map, 2)</c> gives those below 2 % of the typical area.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="percent">The share, in percent, above 0.</param>
    /// <returns>Their IDs (equal areas: in the order of their IDs).</returns>
    public static List<string> Find(ProvinceMap map, double percent)
    {
        ArgumentNullException.ThrowIfNull(map);
        double limit = TypicalArea(map) * percent / 100;
        List<string> found = new List<string>();
        foreach (Province province in map.Provinces)
        {
            if (map.AreaOf(province.Id) < limit)
            {
                found.Add(province.Id);
            }
        }

        SortBySize(map, found);
        return found;
    }

    /// <summary>Sorts provinces from the smallest to the largest (equal areas: by ID, so the order is always the same).</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceIds">The IDs of existing provinces (this list is sorted).</param>
    public static void SortBySize(ProvinceMap map, List<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceIds);
        provinceIds.Sort((a, b) =>
        {
            int bySize = map.AreaOf(a).CompareTo(map.AreaOf(b));
            return bySize != 0 ? bySize : string.CompareOrdinal(a, b);
        });
    }
}
