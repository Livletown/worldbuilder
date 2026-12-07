// ProvinceGroupMover.cs
//
// WHAT: the third part of ProvinceMover ("partial class"): placing SEVERAL
// province outlines at once (step 10c). It is what moving, scaling and
// rotating a whole selection, and pasting copied provinces, all do:
//   - an outline whose province exists is that province at its new place
//     (moved, scaled or rotated: the caller worked out the new outline);
//   - an outline with a new ID is a pasted copy, a new province.
//
// HOW: the same six steps as a single move (ProvinceMover.cs), done for
// the whole group together:
//   1. remember every existing province of the group;
//   2. lift them ALL out first: a border is erased when no province
//      outside the group uses it. Lifting them one by one would be wrong:
//      when two neighbours move together, the first would land on the
//      second's old place, and "neighbours win" would cut it;
//   3. fit each outline to nearby borders (when asked) and draw it, with
//      its holes (a lake, or the edge of an island inside it). Every
//      outline is fitted BEFORE any is drawn, so the provinces of the
//      group are fitted only to the provinces outside it, never to each
//      other: they moved together and already fit each other (fix after
//      0.41.0: islands of a moved archipelago used to be pulled onto each
//      other, a small island could be squashed to nothing, and the move
//      was refused or the islands came out misshapen). The
//      border shared by two provinces of the group is drawn twice at the
//      same place; the second drawing joins the first (AddLine never
//      doubles a border);
//   4. "neighbours win": pieces running through provinces OUTSIDE the
//      group are erased (the group's own provinces are not in the store
//      at this moment, so they never count as neighbours of each other);
//   5. each empty area inside an outline (and outside its holes) goes to
//      that outline's province. A hole stays empty unless a province of
//      the group (its island, moved with it) lands there. With fitting, a
//      thin empty gap along an outline also goes to it, but only a gap
//      that touches something outside the group (a neighbour or a lone
//      line): a narrow strait between two moved islands stays sea (same
//      fix after 0.41.0).
//      If one province of the group would vanish entirely (it landed on
//      other provinces), the whole edit is refused: the user would lose a
//      province without noticing.
//   6. clean-up: a piece of a drawn outline that no province uses on
//      either side (a stray line between two empty slivers) is erased
//      (ProvinceMoverCleanUp.cs).
//
// WHY ONE PLACE FOR MOVE, SCALE, ROTATE AND PASTE: all four are "put these
// outlines there without taking land from the others"; one tested
// algorithm is safer than four similar ones.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Places several province outlines at once (see the file header).</summary>
internal static partial class ProvinceMover
{
    /// <summary>Places outlines for existing provinces (moved) and new ones (pasted copies).</summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="shapes">The outlines; each province ID at most once.</param>
    /// <param name="fitDistance">0: no fitting; above 0: how far outlines may be pulled onto nearby borders.</param>
    /// <param name="snapDistance">The snap distance for drawing, greater than 0.</param>
    /// <param name="refuseIfNothingFitted">True for "fit in place": refused when no border is near enough to fit to.</param>
    /// <param name="pieceOrigins">Filled with: new province ID -> the group province it is a piece of
    /// (a province landing in two separate places is two provinces).</param>
    /// <returns>The report; when refused after the map was changed, the caller must put the map back.</returns>
    public static ProvinceChanges Place(BorderGraph graph, ProvinceStore store, IReadOnlyList<ShapeToPlace> shapes,
        double fitDistance, double snapDistance, bool refuseIfNothingFitted, Dictionary<string, string> pieceOrigins)
    {
        string? problem = CheckShapes(store, shapes);
        if (problem != null)
        {
            return ProvinceChanges.Refused(problem);
        }

        // Steps 1 and 2.
        List<string> removedBorders = new List<string>();
        List<string> removedPoints = new List<string>();
        List<Province> records = RememberAndLiftOut(graph, store, shapes, removedBorders, removedPoints);

        // Lone lines the user drew, remembered before step 3 cuts them:
        // step 6 must never erase them.
        List<List<Position>> loneLines = LoneLinesNear(graph, store, shapes, Math.Max(fitDistance, snapDistance));

        // Step 3.
        bool fitting = fitDistance > 0;
        // Per shape: its rings as planned and as drawn (outline first,
        // then holes); and every drawn ring in one list, for steps 4 and 6,
        // which only ask "does this line lie on a drawn ring?".
        List<List<List<Position>>> planned = new List<List<List<Position>>>();
        List<List<List<Position>>> drawnRings = new List<List<List<Position>>>();
        // "Fit in place" (refuseIfNothingFitted) is the one case where the
        // group's provinces are fitted to each other too: the user asked to
        // close the gaps around and between the selected provinces.
        bool fitToEachOther = refuseIfNothingFitted;
        AddLineResult? drawn = FitAndDrawAll(graph, shapes, fitDistance, snapDistance, fitToEachOther, planned, drawnRings,
            out bool pulled);
        List<List<Position>> drawnOutlines = new List<List<Position>>();
        foreach (List<List<Position>> rings in drawnRings)
        {
            drawnOutlines.AddRange(rings);
        }

        if (drawn == null)
        {
            return ProvinceChanges.Refused("The provinces could not be placed cleanly there; try again, zoomed in.");
        }

        if (refuseIfNothingFitted && !pulled)
        {
            return ProvinceChanges.Refused("Nothing to fit: no other border is near enough.");
        }

        // Step 4.
        List<string> erasedPieces = EraseInsideNeighbours(graph, store, drawn.AddedBorderIds, drawnOutlines, snapDistance, removedPoints);
        removedBorders.AddRange(drawn.RemovedBorderIds);
        removedBorders.AddRange(erasedPieces);

        // Step 5.
        double fit = fitting ? fitDistance : 0;
        // The outer ring (0) holds the holes, so its box is the shape's box.
        List<BoundingBox> drawnBoxes = BoxesAround(OuterRings(drawnRings), 0);
        List<BoundingBox> plannedBoxes = BoxesAround(OuterRings(planned), fit);
        // For the pieces joined in step 6 (already land): any thin gap counts.
        Func<IReadOnlyList<IReadOnlyList<Position>>, Position, string?> ownerOf = (area, inside) =>
            OutlineHolding(shapes, drawnRings, drawnBoxes, planned, plannedBoxes, fit, area, inside, () => true);
        List<BoundingBox> ringBoxes = BoxesAround(drawnOutlines, snapDistance);
        ClaimRules rules = new ClaimRules
        {
            DetachedProvinces = records,
            LeaveUnclaimedEmpty = true,
            ClaimUnclaimed = (face, inside) => OutlineHolding(shapes, drawnRings, drawnBoxes, planned, plannedBoxes, fit,
                face.Outlines(graph), inside,
                () => fitToEachOther || TouchesOutside(graph, face, drawnOutlines, ringBoxes, snapDistance)),
        };
        ProvinceChanges changes = GiveAreas(graph, store, drawn, erasedPieces, removedBorders, removedPoints, rules);
        string? vanished = VanishedProvince(store, shapes, records);
        if (vanished != null)
        {
            return ProvinceChanges.Refused(vanished);
        }

        // Step 6.
        ProvinceChanges joined = JoinTouchingPieces(graph, store, shapes, changes, ownerOf, pieceOrigins);
        return EraseUnusedNewBorders(graph, store, joined, drawnOutlines, loneLines, snapDistance);
    }

    // Steps 1 and 2: remembers every province of the group (existing ones
    // as they are; new ones made from the shape's name and extras), then
    // lifts the existing ones out.
    private static List<Province> RememberAndLiftOut(BorderGraph graph, ProvinceStore store, IReadOnlyList<ShapeToPlace> shapes,
        List<string> removedBorders, List<string> removedPoints)
    {
        List<Province> records = new List<Province>();
        List<string> ids = new List<string>();
        foreach (ShapeToPlace shape in shapes)
        {
            records.Add(store.Has(shape.ProvinceId)
                ? store.Get(shape.ProvinceId)
                : new Province(shape.ProvinceId, shape.Name, new List<ProvinceRing>(), shape.Extras));
            ids.Add(shape.ProvinceId);
        }

        LiftOutAll(graph, store, ids, removedBorders, removedPoints);
        return records;
    }

    /// <summary>
    /// Step 2 (also "delete provinces"): takes every existing province of
    /// the group out, and erases the borders that no province outside the
    /// group uses. IDs that do not exist are ignored.
    /// </summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="provinceIds">The group.</param>
    /// <param name="removedBorders">Filled with the erased borders.</param>
    /// <param name="removedPoints">Filled with the junctions left unused.</param>
    /// <returns>The provinces really taken out.</returns>
    public static List<string> LiftOutAll(BorderGraph graph, ProvinceStore store, IEnumerable<string> provinceIds,
        List<string> removedBorders, List<string> removedPoints)
    {
        HashSet<string> group = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            if (store.Has(provinceId))
            {
                group.Add(provinceId);
            }
        }

        HashSet<string> ownBorderSet = new HashSet<string>(StringComparer.Ordinal);
        List<string> sortedGroup = new List<string>(group);
        sortedGroup.Sort(string.CompareOrdinal);
        foreach (string provinceId in sortedGroup)
        {
            foreach (BorderStep side in store.SidesOf(provinceId))
            {
                string? other = store.OwnerOf(new BorderStep(side.BorderId, !side.Reversed));
                if (other == null || group.Contains(other))
                {
                    ownBorderSet.Add(side.BorderId);
                }
            }
        }

        foreach (string provinceId in group)
        {
            store.Remove(provinceId);
        }

        // Sorted, so the result never depends on the order of a hash set.
        List<string> ownBorders = new List<string>(ownBorderSet);
        ownBorders.Sort(string.CompareOrdinal);
        foreach (string borderId in ownBorders)
        {
            RemoveBorderAndLonePoints(graph, borderId, removedPoints);
            removedBorders.Add(borderId);
        }

        List<string> taken = new List<string>(group);
        taken.Sort(string.CompareOrdinal);
        return taken;
    }

    // Step 3: fits (when asked) every outline with its holes, then draws
    // them all, in the given order. Fitting comes first for all of them:
    // the graph then holds only the borders outside the group (step 2
    // erased the group's own), so the group is never fitted to itself.
    // Only with fitToEachOther ("fit in place") is each shape fitted and
    // drawn in turn, so later shapes are fitted to the earlier ones too.
    // The reports of the drawings are joined into one: a border added by
    // an earlier drawing and cut by a later one is still "added", and one
    // added then removed again is not reported at all.
    // "planned" and "drawnRings" get one entry per shape: its rings.
    private static AddLineResult? FitAndDrawAll(BorderGraph graph, IReadOnlyList<ShapeToPlace> shapes, double fitDistance,
        double snapDistance, bool fitToEachOther, List<List<List<Position>>> planned, List<List<List<Position>>> drawnRings,
        out bool pulledAny)
    {
        List<List<ShapeToPlace>> batches = new List<List<ShapeToPlace>>();
        if (fitToEachOther)
        {
            foreach (ShapeToPlace shape in shapes)
            {
                batches.Add(new List<ShapeToPlace> { shape });
            }
        }
        else
        {
            batches.Add(new List<ShapeToPlace>(shapes));
        }

        pulledAny = false;
        // Sets: a whole map selected can mean thousands of borders, and a
        // list would be searched from the start for every one.
        HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> removed = new HashSet<string>(StringComparer.Ordinal);
        List<string> points = new List<string>();
        foreach (List<ShapeToPlace> batch in batches)
        {
            int first = drawnRings.Count;
            pulledAny = FitAll(graph, batch, fitDistance, snapDistance, planned, drawnRings, out bool tooSmall) || pulledAny;
            if (tooSmall)
            {
                return null;
            }

            for (int i = first; i < drawnRings.Count; i++)
            {
                foreach (List<Position> ring in drawnRings[i])
                {
                    AddLineResult result = graph.AddLine(ring, snapDistance);
                    if (result.WasRefused)
                    {
                        return null;
                    }

                    JoinReports(result, added, changed, removed);
                    points.AddRange(result.AddedPointIds);
                }
            }
        }

        return new AddLineResult(added, changed, removed, points);
    }
}
