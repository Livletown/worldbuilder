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
//   3. fit each outline to nearby borders (when asked) and draw it. The
//      border shared by two provinces of the group is drawn twice at the
//      same place; the second drawing joins the first (AddLine never
//      doubles a border);
//   4. "neighbours win": pieces running through provinces OUTSIDE the
//      group are erased (the group's own provinces are not in the store
//      at this moment, so they never count as neighbours of each other);
//   5. each empty area inside an outline goes to that outline's province.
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
        List<List<Position>> planned = new List<List<Position>>();
        List<List<Position>> drawnOutlines = new List<List<Position>>();
        AddLineResult? drawn = FitAndDrawAll(graph, shapes, fitDistance, snapDistance, planned, drawnOutlines, out bool pulled);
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
        List<BoundingBox> drawnBoxes = BoxesAround(drawnOutlines, 0);
        List<BoundingBox> plannedBoxes = BoxesAround(planned, fit);
        Func<IReadOnlyList<IReadOnlyList<Position>>, Position, string?> ownerOf = (area, inside) =>
            OutlineHolding(shapes, drawnOutlines, drawnBoxes, planned, plannedBoxes, fit, area, inside);
        ClaimRules rules = new ClaimRules
        {
            DetachedProvinces = records,
            LeaveUnclaimedEmpty = true,
            ClaimUnclaimed = (face, inside) => ownerOf(face.Outlines(graph), inside),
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

    // Step 3: fits (when asked) and draws each outline, in the given order.
    // The reports of the drawings are joined into one: a border added by an
    // earlier drawing and cut by a later one is still "added", and one
    // added then removed again is not reported at all.
    private static AddLineResult? FitAndDrawAll(BorderGraph graph, IReadOnlyList<ShapeToPlace> shapes, double fitDistance,
        double snapDistance, List<List<Position>> planned, List<List<Position>> drawnOutlines, out bool pulledAny)
    {
        pulledAny = false;
        // Sets: a whole map selected can mean thousands of borders, and a
        // list would be searched from the start for every one.
        HashSet<string> added = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> changed = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> removed = new HashSet<string>(StringComparer.Ordinal);
        List<string> points = new List<string>();
        foreach (ShapeToPlace shape in shapes)
        {
            List<Position> outline = shape.ClosedOutline();
            planned.Add(outline);
            bool pulled = false;
            List<Position> final = fitDistance > 0
                ? OutlineFitter.SnapToBorders(graph, OutlineFitter.Densify(outline, fitDistance / 2), fitDistance, out pulled)
                : outline;
            pulledAny = pulledAny || pulled;
            // Fitting can pull a tiny outline onto a single junction: then
            // nothing is left to draw (refused, as "too small"). The limit
            // uses the larger of the fit and snap distances: the outlines
            // are drawn with a very small (fine) snap distance, and its
            // square alone would only refuse an area of exactly zero.
            double sizeUnit = Math.Max(fitDistance, snapDistance);
            if (Math.Abs(PolygonMath.TwiceSignedArea(final)) <= sizeUnit * sizeUnit * 1e-6)
            {
                return null;
            }

            drawnOutlines.Add(final);
            AddLineResult result = graph.AddLine(final, snapDistance);
            if (result.WasRefused)
            {
                return null;
            }

            JoinReports(result, added, changed, removed);
            points.AddRange(result.AddedPointIds);
        }

        return new AddLineResult(added, changed, removed, points);
    }

    private static void JoinReports(AddLineResult result, HashSet<string> added, HashSet<string> changed, HashSet<string> removed)
    {
        foreach (string id in result.RemovedBorderIds)
        {
            if (!added.Remove(id))
            {
                changed.Remove(id);
                removed.Add(id);
            }
        }

        foreach (string id in result.ChangedBorderIds)
        {
            if (!added.Contains(id))
            {
                changed.Add(id);
            }
        }

        added.UnionWith(result.AddedBorderIds);
    }

    // Step 5: which province of the group an empty area belongs to: the one
    // whose drawn outline holds it, else (with fitting) the one it lies
    // along as a thin gap; null for none. The group's order decides ties.
    // The boxes skip far outlines quickly.
    private static string? OutlineHolding(IReadOnlyList<ShapeToPlace> shapes, List<List<Position>> drawnOutlines,
        List<BoundingBox> drawnBoxes, List<List<Position>> planned, List<BoundingBox> plannedBoxes, double fitDistance,
        IReadOnlyList<IReadOnlyList<Position>> area, Position inside)
    {
        for (int i = 0; i < shapes.Count; i++)
        {
            if (drawnBoxes[i].Contains(inside) && PolygonMath.Contains(new[] { drawnOutlines[i] }, inside))
            {
                return shapes[i].ProvinceId;
            }
        }

        if (fitDistance > 0)
        {
            for (int i = 0; i < shapes.Count; i++)
            {
                if (plannedBoxes[i].Contains(inside) && OutlineFitter.LiesAlong(area, inside, planned[i], fitDistance))
                {
                    return shapes[i].ProvinceId;
                }
            }
        }

        return null;
    }
}
