// ProvinceMatcher.cs
//
// WHAT: the province part of the opening checks (MapChecker.cs): every
// province must go round exactly one closed area of the map, and no two
// provinces the same area. Also the first-round checks on rings.
//
// WHY: province upkeep (ProvinceUpdater.cs) relies on each province being
// one area. Only the SET of borders of a province is compared with the set
// of borders round each area: two different areas never have the same set.
// Ring order, direction and closing are not checked here: ProvinceMap
// rewrites the rings of every opened province from its area anyway, and
// the file validator (subset 2.1) checks that rings close.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Matches provinces to the closed areas of a map (see the file header).</summary>
internal static class ProvinceMatcher
{
    /// <summary>
    /// The first round of province checks: unique IDs, at least one ring
    /// step, and every step naming a border that exists. Check needs all three.
    /// </summary>
    /// <param name="graph">The map's points and borders.</param>
    /// <param name="provinces">The provinces.</param>
    /// <param name="problems">Receives one sentence per problem.</param>
    public static void CheckRingBorders(BorderGraph graph, List<Province> provinces, List<string> problems)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (Province province in provinces)
        {
            if (!seen.Add(province.Id))
            {
                problems.Add("Province ID '" + province.Id + "' appears twice.");
            }

            int steps = 0;
            foreach (ProvinceRing ring in province.Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    steps++;
                    if (!graph.HasBorder(step.BorderId))
                    {
                        problems.Add("Province '" + province.Id + "': border '" + step.BorderId + "' does not exist.");
                    }
                }
            }

            if (steps == 0)
            {
                problems.Add("Province '" + province.Id + "' has no border around it.");
            }
        }
    }

    /// <summary>Finds the area of each province, reporting provinces that match none, and two on one area.</summary>
    /// <param name="graph">A clean graph (no crossings).</param>
    /// <param name="provinces">The provinces (every ring step names an existing border).</param>
    /// <param name="problems">Receives one sentence per problem.</param>
    /// <returns>The area of each province that matched one.</returns>
    public static Dictionary<string, Face> Match(BorderGraph graph, IReadOnlyList<Province> provinces, List<string> problems)
    {
        Dictionary<string, List<Face>> facesOfBorder = new Dictionary<string, List<Face>>(StringComparer.Ordinal);
        Dictionary<Face, HashSet<string>> bordersOfFace = new Dictionary<Face, HashSet<string>>();
        foreach (Face face in FaceFinder.Find(graph).AllFaces())
        {
            HashSet<string> ids = BorderIds(face);
            bordersOfFace.Add(face, ids);
            foreach (string id in ids)
            {
                if (!facesOfBorder.ContainsKey(id))
                {
                    facesOfBorder.Add(id, new List<Face>());
                }

                facesOfBorder[id].Add(face);
            }
        }

        Dictionary<string, Face> matches = new Dictionary<string, Face>(StringComparer.Ordinal);
        Dictionary<Face, string> provinceOfFace = new Dictionary<Face, string>();
        foreach (Province province in provinces)
        {
            Face? match = FindFace(province, facesOfBorder, bordersOfFace);
            if (match == null)
            {
                problems.Add("Province '" + province.Id + "': its rings do not go exactly round one closed area of the map "
                    + "(for example a hole lying outside it, or a ring following a loose line).");
            }
            else if (provinceOfFace.TryGetValue(match, out string? other))
            {
                problems.Add("Provinces '" + other + "' and '" + province.Id + "' cover the same area.");
            }
            else
            {
                provinceOfFace.Add(match, province.Id);
                matches.Add(province.Id, match);
            }
        }

        return matches;
    }

    private static Face? FindFace(Province province, Dictionary<string, List<Face>> facesOfBorder, Dictionary<Face, HashSet<string>> bordersOfFace)
    {
        HashSet<string> wanted = new HashSet<string>(StringComparer.Ordinal);
        foreach (ProvinceRing ring in province.Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                wanted.Add(step.BorderId);
            }
        }

        if (wanted.Count == 0)
        {
            return null;
        }

        // The area must contain the province's first border, so only the
        // (at most two) areas along that border need comparing.
        string firstId = FirstBorderId(province);
        if (!facesOfBorder.TryGetValue(firstId, out List<Face>? candidates))
        {
            return null;  // a border that bounds no area at all (a loose line)
        }

        foreach (Face candidate in candidates)
        {
            if (bordersOfFace[candidate].SetEquals(wanted))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string FirstBorderId(Province province)
    {
        foreach (ProvinceRing ring in province.Rings)
        {
            if (ring.Steps.Count > 0)
            {
                return ring.Steps[0].BorderId;
            }
        }

        throw new InvalidOperationException("The province has no steps.");
    }

    private static HashSet<string> BorderIds(Face face)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (FaceCycle cycle in face.AllCycles)
        {
            foreach (BorderStep step in cycle.Steps)
            {
                ids.Add(step.BorderId);
            }
        }

        return ids;
    }
}
