// ProvinceUpdater.cs
//
// WHAT: after the borders changed (a line was drawn, or two provinces were
// merged), decides which province each changed area belongs to, and updates
// the provinces.
//
// WHY THIS WAY: an edit only ever touches the areas whose edge contains a
// new or changed border. Those areas are found again (FaceFinder.cs); every
// other province is kept exactly as it was, same object, same rings. For
// each touched area, a position well inside it is taken, and the province
// that covered that position BEFORE the edit is its "claimant":
//   - one area claims a province: it keeps that province's ID and name;
//   - several areas claim the same province (a line cut it in pieces): the
//     LARGEST piece keeps the ID; the others become new provinces with new
//     IDs and a copy of the name and of any extra fields;
//   - an area that claims no province (a loop drawn in empty space, or in an
//     area that had no province) becomes a new province with an empty name.
// A province claimed by no area any more is removed. This happens only when
// snapping squashes a sliver province flat: its area then disappears, or
// joins its neighbour's area, which then keeps the ID of whichever of the
// two provinces covered the position chosen inside it.
//
// Why "a position inside" and not the border IDs: cutting a border gives its
// pieces new IDs, and a small area may be bounded only by new borders. The
// position test works whatever happened to the IDs.
//
// Safety rule: a claim is only accepted for a province that had a side on a
// touched area, or on a changed or removed border. This keeps a rounding
// accident near an edge from handing a new area to an untouched neighbour.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>Updates provinces after an edit (see the file header).</summary>
internal static class ProvinceUpdater
{
    /// <summary>The touched areas: those whose walks contain a step passing the test.</summary>
    /// <param name="layout">The walks of the changed graph.</param>
    /// <param name="isTouched">Says whether a step was touched by the edit.</param>
    /// <returns>The touched areas, in a fixed order.</returns>
    public static List<Face> TouchedFaces(FaceLayout layout, Func<BorderStep, bool> isTouched)
    {
        HashSet<FaceCycle> outers = new HashSet<FaceCycle>();
        foreach (FaceCycle cycle in layout.Cycles)
        {
            bool touched = false;
            foreach (BorderStep step in cycle.Steps)
            {
                if (isTouched(step))
                {
                    touched = true;
                    break;
                }
            }

            if (!touched)
            {
                continue;
            }

            // A touched hole walk changes the area that holds it.
            FaceCycle? outer = cycle.IsOuterEdge ? cycle : layout.ContainerOf(cycle);
            if (outer != null)
            {
                outers.Add(outer);
            }
        }

        List<Face> faces = new List<Face>();
        foreach (FaceCycle cycle in layout.Cycles)
        {
            if (outers.Contains(cycle))
            {
                faces.Add(layout.FaceOf(cycle));
            }
        }

        return faces;
    }

    /// <summary>Gives each touched area a province and updates the store (see the file header).</summary>
    /// <param name="graph">The changed graph.</param>
    /// <param name="store">The provinces, still as they were before the edit.</param>
    /// <param name="faces">The touched areas.</param>
    /// <param name="affected">Provinces that had a side on a changed or removed border.</param>
    /// <param name="renameClaim">For a merge: maps the absorbed province to the kept one. Null otherwise.</param>
    /// <param name="borders">The border changes, copied into the report.</param>
    /// <param name="removedPointIds">The removed points, copied into the report.</param>
    /// <returns>The report.</returns>
    public static ProvinceChanges Apply(BorderGraph graph, ProvinceStore store, List<Face> faces, HashSet<string> affected,
        Func<string, string>? renameClaim, AddLineResult borders, IEnumerable<string> removedPointIds)
    {
        HashSet<string> mayClaim = new HashSet<string>(affected, StringComparer.Ordinal);
        foreach (Face face in faces)
        {
            foreach (FaceCycle cycle in face.AllCycles)
            {
                foreach (BorderStep step in cycle.Steps)
                {
                    string? owner = store.OwnerOf(step);
                    if (owner != null)
                    {
                        mayClaim.Add(owner);
                    }
                }
            }
        }

        // 1. Every claim is found while the store still holds the old outlines.
        Dictionary<string, List<Face>> claims = new Dictionary<string, List<Face>>(StringComparer.Ordinal);
        List<Face> unclaimed = new List<Face>();
        foreach (Face face in faces)
        {
            string? claimant = FindClaimant(graph, store, face, mayClaim);
            if (claimant != null && renameClaim != null)
            {
                claimant = renameClaim(claimant);
            }

            if (claimant == null)
            {
                unclaimed.Add(face);
            }
            else
            {
                if (!claims.ContainsKey(claimant))
                {
                    claims.Add(claimant, new List<Face>());
                }

                claims[claimant].Add(face);
            }
        }

        // 2. Remove every province concerned, remembering it.
        Dictionary<string, Province> old = new Dictionary<string, Province>(StringComparer.Ordinal);
        HashSet<string> concerned = new HashSet<string>(affected, StringComparer.Ordinal);
        concerned.UnionWith(claims.Keys);
        foreach (string id in concerned)
        {
            if (store.Has(id))
            {
                old.Add(id, store.Get(id));
                store.Remove(id);
            }
        }

        // 3. Put them back, one per area.
        List<string> added = new List<string>();
        List<string> changed = new List<string>();
        List<string> claimantIds = new List<string>(claims.Keys);
        claimantIds.Sort(string.CompareOrdinal);
        foreach (string id in claimantIds)
        {
            List<Face> pieces = claims[id];
            pieces.Sort((first, second) => CompareBySize(graph, first, second));
            Province before = old[id];
            store.Add(graph, new Province(id, before.Name, pieces[0].ToRings(), before.Extras), pieces[0]);
            changed.Add(id);
            for (int i = 1; i < pieces.Count; i++)
            {
                string newId = StableIds.NewProvinceId();
                store.Add(graph, new Province(newId, before.Name, pieces[i].ToRings(), before.Extras), pieces[i]);
                added.Add(newId);
            }
        }

        foreach (Face face in unclaimed)
        {
            string newId = StableIds.NewProvinceId();
            store.Add(graph, new Province(newId, string.Empty, face.ToRings()), face);
            added.Add(newId);
        }

        List<string> removed = new List<string>();
        foreach (string id in old.Keys)
        {
            if (!claims.ContainsKey(id))
            {
                removed.Add(id);
            }
        }

        return new ProvinceChanges(added, changed, removed, borders, removedPointIds);
    }

    private static string? FindClaimant(BorderGraph graph, ProvinceStore store, Face face, HashSet<string> mayClaim)
    {
        Position? inside = PolygonMath.InnerPosition(face.Outlines(graph));
        if (inside == null)
        {
            return null;
        }

        string? claimant = store.FindAt(inside.Value);
        return claimant != null && mayClaim.Contains(claimant) ? claimant : null;
    }

    // Largest area first; equal areas by the position of the outer walk's
    // first corner (never by random IDs, see GeometricOrder.cs).
    private static int CompareBySize(BorderGraph graph, Face first, Face second)
    {
        int byArea = second.TwiceArea.CompareTo(first.TwiceArea);
        if (byArea != 0)
        {
            return byArea;
        }

        return GeometricOrder.ComparePositions(first.Outer.Outline(graph)[0], second.Outer.Outline(graph)[0]);
    }
}
