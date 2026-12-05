// ProvinceMerger.cs
//
// WHAT: merges two neighbouring provinces into one.
//
// WHY: design document, "Draw provinces": "merge two by selecting both".
//
// HOW:
//   1. Find the borders the two provinces share: one side belongs to the
//      first, the other side to the second. None: the merge is refused.
//   2. Remove those borders, and the junction points no border uses any more.
//      Points where two remaining borders now meet end to end are kept, so
//      that no other border changes ID (their recipes stay attached).
//   3. Find the areas again around the two provinces and give the merged
//      area to the kept province (ProvinceUpdater.cs, which treats the
//      absorbed province as if it were the kept one).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Merges two provinces (see the file header).</summary>
internal static class ProvinceMerger
{
    /// <summary>Merges the absorbed province into the kept one.</summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="keptId">The province that stays.</param>
    /// <param name="absorbedId">The province that disappears.</param>
    /// <returns>The report; refused when the two share no border.</returns>
    public static ProvinceChanges Merge(BorderGraph graph, ProvinceStore store, string keptId, string absorbedId)
    {
        ArgumentNullException.ThrowIfNull(keptId);
        ArgumentNullException.ThrowIfNull(absorbedId);
        if (!store.Has(keptId) || !store.Has(absorbedId))
        {
            throw new ArgumentException("Both provinces must exist.", nameof(keptId));
        }

        if (keptId == absorbedId)
        {
            throw new ArgumentException("A province cannot be merged with itself.", nameof(absorbedId));
        }

        // Step 1.
        List<string> shared = new List<string>();
        foreach (BorderStep side in store.SidesOf(keptId))
        {
            BorderStep otherSide = new BorderStep(side.BorderId, !side.Reversed);
            if (store.OwnerOf(otherSide) == absorbedId)
            {
                shared.Add(side.BorderId);
            }
        }

        if (shared.Count == 0)
        {
            return ProvinceChanges.Refused("These two provinces do not share a border.");
        }

        // Step 2.
        List<string> removedPoints = new List<string>();
        foreach (string borderId in shared)
        {
            Border border = graph.GetBorder(borderId);
            graph.RemoveBorder(borderId);
            RemoveIfUnused(graph, border.StartPointId, removedPoints);
            RemoveIfUnused(graph, border.EndPointId, removedPoints);
        }

        // Step 3. The touched areas are those along any former side of the two.
        FaceLayout layout = FaceFinder.Find(graph);
        List<Face> faces = ProvinceUpdater.TouchedFaces(layout, step =>
        {
            string? owner = store.OwnerOf(step);
            return owner == keptId || owner == absorbedId;
        });
        HashSet<string> affected = new HashSet<string>(StringComparer.Ordinal) { keptId, absorbedId };
        AddLineResult borders = new AddLineResult(new string[0], new string[0], shared, new string[0]);
        return ProvinceUpdater.Apply(graph, store, faces, affected, borders, removedPoints,
            new ClaimRules { Rename = id => id == absorbedId ? keptId : id });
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
