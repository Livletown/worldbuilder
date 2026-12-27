// BorderEraser.cs
//
// WHAT: erases borders (the eraser tool, step 6b) and updates the provinces.
//
// WHAT HAPPENS TO THE PROVINCES, border by border:
//   - a border between two provinces: the two become one, like a merge.
//     The LARGER province keeps its ID and name (it is usually the one the
//     user thinks of as "the province"; the smaller one is the part erased
//     into it). Erasing several borders at once can join many provinces:
//     the largest of each joined group keeps its ID. A caller can name
//     provinces that must give way (0.81.0): one of them keeps its ID only
//     when all the others of its group must give way too.
//   - a border with a province on one side only (a coast): if the province
//     is then open to the outside, it disappears; its other borders stay,
//     as lone lines, which the user can close again with the pen. If the
//     empty side was an enclosed empty area (a lake, or the hole a moved
//     province left), the province takes that area in instead.
//   - a border with no province on either side (a lone line), or with the
//     same province on both sides (a loose line inside a province): it is
//     simply removed.
// Junction points that no border uses any more are removed too. Points
// where two remaining borders now meet end to end are kept, so that no
// other border changes ID (their recipes stay attached), as in a merge.
//
// HOW: like ProvinceMerger.cs: remove the borders, find the areas again
// around the provinces concerned, and let ProvinceUpdater.cs give each area
// its province, with every province of a joined group renamed to the
// group's largest one.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Erases borders and updates the provinces (see the file header).</summary>
internal static class BorderEraser
{
    /// <summary>Erases borders.</summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="borderIds">The borders to erase; IDs that do not exist are ignored.</param>
    /// <param name="givingWay">Provinces that take the ID of the other one when they are joined, even when they are larger; null for none.</param>
    /// <returns>The report; refused when none of the borders exists.</returns>
    public static ProvinceChanges Erase(BorderGraph graph, ProvinceStore store, IEnumerable<string> borderIds,
        IReadOnlySet<string>? givingWay = null)
    {
        ArgumentNullException.ThrowIfNull(borderIds);
        List<string> erased = new List<string>();
        foreach (string id in borderIds)
        {
            if (graph.HasBorder(id) && !erased.Contains(id))
            {
                erased.Add(id);
            }
        }

        if (erased.Count == 0)
        {
            return ProvinceChanges.Refused("There is no border here to erase.");
        }

        // 1. Who is on each side, read before anything changes.
        HashSet<string> affected = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, string> groupOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string id in erased)
        {
            string? left = store.OwnerOf(new BorderStep(id, false));
            string? right = store.OwnerOf(new BorderStep(id, true));
            AddProvince(left, affected, groupOf);
            AddProvince(right, affected, groupOf);
            if (left != null && right != null)
            {
                Join(store, groupOf, left, right, givingWay);
            }
        }

        // 2. Remove the borders and the points left without any border.
        List<string> removedPoints = new List<string>();
        foreach (string id in erased)
        {
            Border border = graph.GetBorder(id);
            graph.RemoveBorder(id);
            RemoveIfUnused(graph, border.StartPointId, removedPoints);
            RemoveIfUnused(graph, border.EndPointId, removedPoints);
        }

        // 3. Find the areas again along every former side of the provinces concerned.
        FaceLayout layout = FaceFinder.Find(graph);
        List<Face> faces = ProvinceUpdater.TouchedFaces(layout, step =>
        {
            string? owner = store.OwnerOf(step);
            return owner != null && affected.Contains(owner);
        });
        AddLineResult borders = new AddLineResult(new string[0], new string[0], erased, new string[0]);
        ClaimRules rules = new ClaimRules
        {
            Rename = id => GroupLeader(groupOf, id),
            ClaimUnclaimed = (face, inside) => LeaderAlong(store, groupOf, affected, face),
        };
        return ProvinceUpdater.Apply(graph, store, faces, affected, borders, removedPoints, rules);
    }

    // For an area that no province covers at the position chosen inside it,
    // for example a province joined with the empty lake whose shore was
    // erased: the area goes to the (leader of the) largest province that
    // had a side on its edge. So the lake always fills, wherever it lies.
    private static string? LeaderAlong(ProvinceStore store, Dictionary<string, string> groupOf, HashSet<string> affected, Face face)
    {
        string? best = null;
        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                string? owner = store.OwnerOf(step);
                if (owner == null || !affected.Contains(owner))
                {
                    continue;
                }

                string leader = GroupLeader(groupOf, owner);
                bool better = best == null || store.TwiceAreaOf(leader) > store.TwiceAreaOf(best)
                    || (store.TwiceAreaOf(leader) == store.TwiceAreaOf(best) && string.CompareOrdinal(leader, best) < 0);
                if (better)
                {
                    best = leader;
                }
            }
        }

        return best;
    }

    private static void AddProvince(string? provinceId, HashSet<string> affected, Dictionary<string, string> groupOf)
    {
        if (provinceId != null && affected.Add(provinceId))
        {
            groupOf[provinceId] = provinceId;  // alone in its own group at first
        }
    }

    // Joins the groups of two provinces ("union-find", the classic way to
    // keep track of groups that grow by joining). The leader of a group is
    // its largest province (one that does not give way, if there is one);
    // equal areas: the smaller ID, so the result never depends on the order
    // of the borders.
    private static void Join(ProvinceStore store, Dictionary<string, string> groupOf, string first, string second,
        IReadOnlySet<string>? givingWay)
    {
        string a = GroupLeader(groupOf, first);
        string b = GroupLeader(groupOf, second);
        if (a == b)
        {
            return;
        }

        double areaA = store.TwiceAreaOf(a);
        double areaB = store.TwiceAreaOf(b);
        bool aLeads = areaA > areaB || (areaA == areaB && string.CompareOrdinal(a, b) < 0);
        bool aGivesWay = givingWay != null && givingWay.Contains(a);
        bool bGivesWay = givingWay != null && givingWay.Contains(b);
        if (aGivesWay != bGivesWay)
        {
            aLeads = bGivesWay;
        }

        if (aLeads)
        {
            groupOf[b] = a;
        }
        else
        {
            groupOf[a] = b;
        }
    }

    // Follows the chain of leaders up to the top one. A province that was
    // never on an erased border is its own leader.
    private static string GroupLeader(Dictionary<string, string> groupOf, string provinceId)
    {
        string current = provinceId;
        while (groupOf.TryGetValue(current, out string? next) && next != current)
        {
            current = next;
        }

        return current;
    }

    private static void RemoveIfUnused(BorderGraph graph, string pointId, List<string> removedPoints)
    {
        if (graph.HasPoint(pointId) && graph.DegreeOf(pointId) == 0)
        {
            graph.RemovePoint(pointId);
            removedPoints.Add(pointId);
        }
    }
}
