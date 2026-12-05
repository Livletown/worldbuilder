// SplitCleanup.cs
//
// WHAT: after the split's lines are drawn, joins the extra small pieces
// to their neighbours, so the map gets one province per planned province.
//
// WHY: a styled line wanders around its guide. Near a meeting point it
// can cross a line drawn just before it, and cut off a tiny piece (seen
// in the first test pictures of step 10d: 3 to 6 tiny extra provinces in
// a split into 30 or 120). The pen accepts such a piece because the
// rough guide crossed that line too; here, nobody drew it on purpose.
//
// HOW:
//   1. each piece gets the number of the planned province it mostly
//      covers (counted on the grid cells inside it);
//   2. a piece with no number (outside every planned province: should
//      not happen) is an extra piece; when several pieces share a number, the largest stays and each
//      smaller one is merged into the neighbouring piece it shares the
//      longest border with (normally the largest of its own number);
//   3. the split province's own ID is never merged away (it keeps its
//      values and its place in groups); a merge that would remove it is
//      done the other way round.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Splitting;

/// <summary>Joins the extra pieces of a split (see the file header).</summary>
public static class SplitCleanup
{
    /// <summary>
    /// The planned province that a map province mostly covers: the planned
    /// number found most often at the middles of the grid cells inside it.
    /// A piece too small to hold a cell middle takes the number at a point
    /// well inside it.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="provinceId">An existing province.</param>
    /// <returns>The planned province's number, or -1 when none.</returns>
    public static int PlanNumberOf(ProvinceMap map, SplitPlan plan, string provinceId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(plan);
        IReadOnlyList<IReadOnlyList<Position>> outlines = map.OutlinesOf(provinceId);
        Dictionary<int, int> votes = plan.CountNumbersInside(outlines);
        int best = -1;
        int bestVotes = 0;
        foreach (KeyValuePair<int, int> entry in votes)
        {
            if (entry.Key >= 0 && (entry.Value > bestVotes || (entry.Value == bestVotes && entry.Key < best)))
            {
                best = entry.Key;
                bestVotes = entry.Value;
            }
        }

        if (best >= 0)
        {
            return best;
        }

        Position? inside = PolygonMath.InnerPosition(outlines);
        return inside == null ? -1 : plan.ProvinceAt(inside.Value);
    }

    /// <summary>Merges every extra piece into a neighbour (see the file header).</summary>
    /// <param name="map">The map, after the split's lines were drawn.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="pieceIds">The provinces the split made (the split province included).</param>
    public static void JoinSlivers(ProvinceMap map, SplitPlan plan, List<string> pieceIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(pieceIds);
        Dictionary<int, string> largest = new Dictionary<int, string>();
        Dictionary<string, double> areas = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (string id in pieceIds)
        {
            areas[id] = SplitGrid.AreaOf(map.OutlinesOf(id));
        }

        List<string> extras = new List<string>();
        foreach (string id in pieceIds)
        {
            int number = PlanNumberOf(map, plan, id);
            if (number < 0)
            {
                extras.Add(id);
                continue;
            }

            if (!largest.TryGetValue(number, out string? kept))
            {
                largest[number] = id;
                continue;
            }

            bool replaces = areas[id] > areas[kept] || (areas[id] == areas[kept] && string.CompareOrdinal(id, kept) < 0);
            extras.Add(replaces ? kept : id);
            if (replaces)
            {
                largest[number] = id;
            }
        }

        // Smallest first, so a sliver between two slivers still finds a big neighbour.
        extras.Sort((a, b) => areas[a] != areas[b] ? areas[a].CompareTo(areas[b]) : string.CompareOrdinal(a, b));
        HashSet<string> pieces = new HashSet<string>(pieceIds, StringComparer.Ordinal);
        foreach (string extra in extras)
        {
            if (map.HasProvince(extra))
            {
                MergeIntoBestNeighbour(map, plan.ProvinceId, extra, pieces);
            }
        }
    }

    /// <summary>
    /// Erases the new borders that end nowhere (a loose end: a point used by
    /// this border only), again and again until none is left, so a refused
    /// piece never leaves half a border inside a province.
    /// </summary>
    /// <param name="map">The map.</param>
    /// <param name="bordersBefore">The IDs of the borders that existed before the split (never erased).</param>
    public static void RemoveLooseEnds(ProvinceMap map, HashSet<string> bordersBefore)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(bordersBefore);
        for (int round = 0; round < 1000; round++)
        {
            List<string> loose = new List<string>();
            foreach (Border border in map.Borders)
            {
                bool closedLoop = border.StartPointId == border.EndPointId;
                bool endsNowhere = map.BorderCountAt(border.StartPointId) == 1 || map.BorderCountAt(border.EndPointId) == 1;
                if (!bordersBefore.Contains(border.Id) && !closedLoop && endsNowhere)
                {
                    loose.Add(border.Id);
                }
            }

            if (loose.Count == 0)
            {
                return;
            }

            map.EraseBorders(loose);
        }
    }

    // Merges a piece into the piece of the split it shares the longest border with.
    private static void MergeIntoBestNeighbour(ProvinceMap map, string splitId, string extra, HashSet<string> pieces)
    {
        Dictionary<string, double> shared = SharedBorderLengths(map, extra);
        string? best = null;
        foreach (KeyValuePair<string, double> entry in shared)
        {
            bool better = best == null || entry.Value > shared[best]
                || (entry.Value == shared[best] && string.CompareOrdinal(entry.Key, best) < 0);
            if (pieces.Contains(entry.Key) && map.HasProvince(entry.Key) && better)
            {
                best = entry.Key;
            }
        }

        if (best == null)
        {
            return;
        }

        // The split province's own ID is never merged away.
        if (extra == splitId)
        {
            map.MergeProvinces(extra, best);
        }
        else
        {
            map.MergeProvinces(best, extra);
        }
    }

    // For each neighbour of a province: the length of the borders they share.
    private static Dictionary<string, double> SharedBorderLengths(ProvinceMap map, string provinceId)
    {
        Dictionary<string, double> lengths = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                string? left = map.ProvinceOnLeftOf(step);
                string? right = map.ProvinceOnLeftOf(new BorderStep(step.BorderId, !step.Reversed));
                string? other = left == provinceId ? right : left;
                if (other == null || other == provinceId)
                {
                    continue;
                }

                List<Position> line = map.FullLine(map.GetBorder(step.BorderId));
                double length = 0;
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    length += SegmentMath.Distance(line[i], line[i + 1]);
                }

                lengths[other] = lengths.GetValueOrDefault(other) + length;
            }
        }

        return lengths;
    }
}
