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
//   - several areas claim the same province (a line cut it in pieces): one
//     piece keeps the ID (chosen by PieceRanking.cs: normally the largest,
//     but never an island drawn inside another piece); the others become
//     new provinces with new IDs and a copy of the name and extra fields;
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
//
// Moving a province (step 6b, ProvinceMover.cs) uses one more rule: the
// moved province is taken out of the store first ("detached"), so no area
// can claim it by position. Instead, an unclaimed area that the mover says
// belongs to it goes to it, and every other unclaimed area stays EMPTY
// (no new province): an empty hole left behind by a move is not a new
// province the user asked for.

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
    /// <param name="detached">For a move: the moved province, already taken out of the store. Null otherwise.</param>
    /// <param name="goesToDetached">For a move: says whether an unclaimed area (given with a position inside it) belongs to the moved province.</param>
    /// <returns>The report.</returns>
    public static ProvinceChanges Apply(BorderGraph graph, ProvinceStore store, List<Face> faces, HashSet<string> affected,
        Func<string, string>? renameClaim, AddLineResult borders, IEnumerable<string> removedPointIds,
        Province? detached = null, Func<Face, Position, bool>? goesToDetached = null)
    {
        // 1. Every claim is found while the store still holds the old outlines.
        List<Face> unclaimed = new List<Face>();
        Dictionary<string, List<Face>> claims = FindClaims(graph, store, faces, affected, renameClaim, unclaimed);
        if (detached != null)
        {
            ClaimForDetached(graph, detached.Id, goesToDetached, claims, unclaimed);
        }

        // 2. Remove every province concerned, remembering it.
        HashSet<string> concerned = new HashSet<string>(affected, StringComparer.Ordinal);
        concerned.UnionWith(claims.Keys);
        Dictionary<string, Province> old = RemoveAll(store, concerned);
        if (detached != null)
        {
            old[detached.Id] = detached;
        }

        // 3. Put them back, one per area; unclaimed areas become new provinces.
        List<string> added = new List<string>();
        List<string> changed = new List<string>();
        PutBack(graph, store, claims, old, added, changed);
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

    // The move rule of the file header: unclaimed areas that belong to the
    // moved province go to it; the others are left empty (the list is cleared).
    private static void ClaimForDetached(BorderGraph graph, string detachedId, Func<Face, Position, bool>? goesToDetached,
        Dictionary<string, List<Face>> claims, List<Face> unclaimed)
    {
        List<Face> mine = new List<Face>();
        foreach (Face face in unclaimed)
        {
            Position? inside = PolygonMath.InnerPosition(face.Outlines(graph));
            if (inside != null && goesToDetached != null && goesToDetached(face, inside.Value))
            {
                mine.Add(face);
            }
        }

        unclaimed.Clear();
        if (mine.Count > 0)
        {
            claims[detachedId] = mine;
        }
    }

    // Which old province each touched area comes from. Areas claiming
    // nothing are added to "unclaimed".
    private static Dictionary<string, List<Face>> FindClaims(BorderGraph graph, ProvinceStore store, List<Face> faces,
        HashSet<string> affected, Func<string, string>? renameClaim, List<Face> unclaimed)
    {
        HashSet<string> mayClaim = MayBeClaimed(store, faces, affected);
        Dictionary<string, List<Face>> claims = new Dictionary<string, List<Face>>(StringComparer.Ordinal);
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
                continue;
            }

            if (!claims.ContainsKey(claimant))
            {
                claims.Add(claimant, new List<Face>());
            }

            claims[claimant].Add(face);
        }

        return claims;
    }

    // The safety rule of the file header: provinces with a side on a touched
    // area, or on a changed or removed border.
    private static HashSet<string> MayBeClaimed(ProvinceStore store, List<Face> faces, HashSet<string> affected)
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

        return mayClaim;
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

    private static Dictionary<string, Province> RemoveAll(ProvinceStore store, HashSet<string> ids)
    {
        Dictionary<string, Province> removed = new Dictionary<string, Province>(StringComparer.Ordinal);
        foreach (string id in ids)
        {
            if (store.Has(id))
            {
                removed.Add(id, store.Get(id));
                store.Remove(id);
            }
        }

        return removed;
    }

    // For each claimed province: the first piece (PieceRanking.cs) keeps the
    // ID, name and extra fields; the other pieces copy the name and extras.
    private static void PutBack(BorderGraph graph, ProvinceStore store, Dictionary<string, List<Face>> claims,
        Dictionary<string, Province> old, List<string> added, List<string> changed)
    {
        List<string> claimantIds = new List<string>(claims.Keys);
        claimantIds.Sort(string.CompareOrdinal);
        foreach (string id in claimantIds)
        {
            List<Face> pieces = claims[id];
            PieceRanking.Sort(graph, pieces);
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
    }
}
