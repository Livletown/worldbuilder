// RegionFinder.cs
//
// WHAT: finds the regions of a map mode: groups of provinces that touch
// (share a border) and have the same value, for example every touching
// province whose religion is "Catholic". Two separate Catholic areas are
// two regions, so each gets its own name on the map, as on Paradox maps.
// For each region it also lists the borders on its edge.
//
// WHY: a name is written once per region, not once per province, and its
// place depends on the region's whole shape. The edge borders are all that
// is needed to know that shape (LabelPlacer fills the inside from them).
//
// HOW: "union-find" (also called disjoint sets, a classic method; see any
// algorithms book, for example Cormen et al., "Introduction to Algorithms",
// chapter 19): every province starts as its own region; each border between
// two provinces with the same value joins their regions. Then each edge
// border is a border used an ODD number of times by the region's provinces
// (once: the other side is another value or the sea; twice: both sides are
// inside, so it is not an edge).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>
/// One region: touching provinces with the same value.
/// Example: Key "religion-catholic", 12 province IDs, 30 edge borders.
/// </summary>
/// <param name="Key">The value shared by the region's provinces (what the map mode compares).</param>
/// <param name="ProvinceIds">The provinces of the region, in map order.</param>
/// <param name="EdgeBorderIds">The borders on the region's edge (outer edge and holes), in map order.</param>
public sealed record MapRegion(string Key, IReadOnlyList<string> ProvinceIds, IReadOnlyList<string> EdgeBorderIds);

/// <summary>Finds the regions of a map mode (see the file header).</summary>
public static class RegionFinder
{
    /// <summary>Groups touching provinces with the same value into regions.</summary>
    /// <param name="map">The map.</param>
    /// <param name="keyOf">Gives a province's value as a key (by province ID), or null when it has none; provinces without a key belong to no region.</param>
    /// <returns>The regions, in the order of their first province in the map.</returns>
    public static List<MapRegion> Find(ProvinceMap map, Func<string, string?> keyOf)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(keyOf);
        IReadOnlyList<Province> provinces = map.Provinces;

        // Each province's key and its position in the list (the union-find works on positions).
        string?[] keys = new string?[provinces.Count];
        Dictionary<string, int> positionOf = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < provinces.Count; i++)
        {
            keys[i] = keyOf(provinces[i].Id);
            positionOf.Add(provinces[i].Id, i);
        }

        // Which provinces use each border (one or two).
        Dictionary<string, List<int>> usersOf = BorderUsers(provinces);

        // Join the two sides of every border whose sides share a key.
        int[] parent = new int[provinces.Count];
        for (int i = 0; i < parent.Length; i++)
        {
            parent[i] = i;
        }

        foreach (List<int> users in usersOf.Values)
        {
            if (users.Count == 2 && keys[users[0]] != null && keys[users[0]] == keys[users[1]])
            {
                Join(parent, users[0], users[1]);
            }
        }

        return Collect(provinces, keys, parent);
    }

    // Border ID -> positions of the provinces whose rings use it.
    private static Dictionary<string, List<int>> BorderUsers(IReadOnlyList<Province> provinces)
    {
        Dictionary<string, List<int>> usersOf = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        for (int i = 0; i < provinces.Count; i++)
        {
            foreach (ProvinceRing ring in provinces[i].Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    if (!usersOf.TryGetValue(step.BorderId, out List<int>? users))
                    {
                        users = new List<int>(2);
                        usersOf.Add(step.BorderId, users);
                    }

                    if (!users.Contains(i))
                    {
                        users.Add(i);
                    }
                }
            }
        }

        return usersOf;
    }

    // Builds the region list from the joined provinces, with each region's edge borders.
    private static List<MapRegion> Collect(IReadOnlyList<Province> provinces, string?[] keys, int[] parent)
    {
        Dictionary<int, List<int>> membersOf = new Dictionary<int, List<int>>();
        List<int> roots = new List<int>();
        for (int i = 0; i < provinces.Count; i++)
        {
            if (keys[i] == null)
            {
                continue;
            }

            int root = RootOf(parent, i);
            if (!membersOf.TryGetValue(root, out List<int>? members))
            {
                members = new List<int>();
                membersOf.Add(root, members);
                roots.Add(root);
            }

            members.Add(i);
        }

        List<MapRegion> regions = new List<MapRegion>();
        foreach (int root in roots)
        {
            List<int> members = membersOf[root];
            List<string> ids = new List<string>();

            // How many times the region's rings use each border, in first-seen order.
            Dictionary<string, int> uses = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> seen = new List<string>();
            foreach (int member in members)
            {
                ids.Add(provinces[member].Id);
                foreach (ProvinceRing ring in provinces[member].Rings)
                {
                    foreach (BorderStep step in ring.Steps)
                    {
                        uses.TryGetValue(step.BorderId, out int count);
                        if (count == 0)
                        {
                            seen.Add(step.BorderId);
                        }

                        uses[step.BorderId] = count + 1;
                    }
                }
            }

            List<string> edges = seen.FindAll(borderId => uses[borderId] % 2 == 1);
            regions.Add(new MapRegion(keys[root]!, ids, edges));
        }

        return regions;
    }

    // The representative of a province's region. Path halving keeps the
    // chains short, so joining thousands of provinces stays fast.
    private static int RootOf(int[] parent, int i)
    {
        while (parent[i] != i)
        {
            parent[i] = parent[parent[i]];
            i = parent[i];
        }

        return i;
    }

    // Puts two provinces in the same region. The smaller position becomes the
    // root, so the result never depends on the order of a dictionary.
    private static void Join(int[] parent, int a, int b)
    {
        int rootA = RootOf(parent, a);
        int rootB = RootOf(parent, b);
        if (rootA < rootB)
        {
            parent[rootB] = rootA;
        }
        else if (rootB < rootA)
        {
            parent[rootA] = rootB;
        }
    }
}
