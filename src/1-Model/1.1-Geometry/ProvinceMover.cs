// ProvinceMover.cs
//
// WHAT: moves a province to another place on the map, and can "fit" it to
// the borders of the provinces it lands next to (step 6b).
//
// HOW, in five steps:
//   1. Remember the province (ID, name, extra fields) and its outer outline.
//   2. Lift it out: the province is taken out of the store, and its borders
//      that no other province uses are erased. Borders it shared with a
//      neighbour stay, because the neighbour still needs them: where the
//      province was, an empty area (or the open outside) remains.
//   3. Shift the outline by the offset. With fitting, positions are added
//      along long segments and every position within the fit distance of a
//      border is pulled onto it (OutlineFitter.cs).
//   4. Draw the shifted outline as a closed line (BorderGraph.AddLine cuts
//      it at every crossing). "Neighbours win": every piece of it that runs
//      through an existing province is erased again, so the moved province
//      never takes land from its neighbours; it fills only empty space.
//   5. Give the areas their provinces (ProvinceUpdater.cs): the areas
//      inside the shifted outline that no province covered become the moved
//      province, which keeps its ID, name and extra fields. With fitting,
//      thin gaps along the outline (every corner within the fit distance of
//      it) join the moved province too. Other empty areas stay empty.
//
// WHY "NEIGHBOURS WIN": a province is usually moved to fill a gap or to sit
// against a coast; cutting into the neighbours would silently change
// provinces the user did not touch. If nothing of the province remains
// (dropped entirely on other provinces), the move is refused.
//
// Not supported yet: provinces with holes (a lake, or a province inside):
// what should happen to what is inside is a question for Alban. The
// recipes of the moved borders are not moved with them (the borders are
// new); the moved coast keeps its shape, only not its recipe.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>Moves a province, optionally fitting it to its new neighbours (see the file header).</summary>
internal static class ProvinceMover
{
    // A position closer than this share of the snap distance to an outline
    // counts as lying on it. Junctions are placed exactly on existing
    // borders, so pieces of them lie on their old outline to within rounding.
    private const double OnOutlineFraction = 0.001;

    /// <summary>Moves a province.</summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="provinceId">The province to move.</param>
    /// <param name="offset">How far to move it (X and Y, map units).</param>
    /// <param name="fitDistance">0: no fitting; above 0: how far the outline may be pulled onto nearby borders.</param>
    /// <param name="snapDistance">The snap distance for drawing the new outline, greater than 0.</param>
    /// <returns>
    /// The report. When refused AFTER the map was changed (the province would
    /// vanish), the caller must put the map back; MapEditor does this for every command.
    /// </returns>
    public static ProvinceChanges Move(BorderGraph graph, ProvinceStore store, string provinceId, Position offset,
        double fitDistance, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!store.Has(provinceId))
        {
            throw new ArgumentException($"Province '{provinceId}' does not exist.", nameof(provinceId));
        }

        Province province = store.Get(provinceId);
        if (province.Rings.Count > 1)
        {
            return ProvinceChanges.Refused("Provinces with a hole (a lake or a province inside) cannot be moved yet.");
        }

        bool fitting = fitDistance > 0;
        if (offset.X == 0 && offset.Y == 0 && !fitting)
        {
            return ProvinceChanges.Refused("The province was not moved.");
        }

        // Step 1. The outline, closed (first position repeated at the end), then shifted.
        List<Position> shifted = new List<Position>();
        foreach (Position p in FaceCycle.OutlineOf(graph, province.Rings[0].Steps))
        {
            shifted.Add(new Position(p.X + offset.X, p.Y + offset.Y));
        }

        shifted.Add(shifted[0]);

        // Step 2.
        List<string> removedBorders = new List<string>();
        List<string> removedPoints = new List<string>();
        LiftOut(graph, store, provinceId, removedBorders, removedPoints);

        // Step 3.
        List<Position> outline = fitting
            ? OutlineFitter.SnapToBorders(graph, OutlineFitter.Densify(shifted, fitDistance / 2), fitDistance)
            : shifted;
        if (outline.Count < 4)
        {
            return ProvinceChanges.Refused("The moved outline would be too small.");
        }

        // Step 4.
        AddLineResult drawn = graph.AddLine(outline, snapDistance);
        if (drawn.WasRefused)
        {
            return ProvinceChanges.Refused("The province could not be placed cleanly there; try again, zoomed in.");
        }

        List<string> erasedPieces = EraseInsideNeighbours(graph, store, drawn.AddedBorderIds, outline, snapDistance, removedPoints);
        removedBorders.AddRange(drawn.RemovedBorderIds);
        removedBorders.AddRange(erasedPieces);

        // Step 5.
        ProvinceChanges changes = GiveAreas(graph, store, province, drawn, erasedPieces, removedBorders, removedPoints,
            (face, inside) => PolygonMath.Contains(new[] { outline }, inside)
                || (fitting && OutlineFitter.LiesAlong(face.Outlines(graph), shifted, fitDistance)));
        if (!store.Has(provinceId))
        {
            return ProvinceChanges.Refused("Nothing of the province would remain there: other provinces cover that place.");
        }

        return changes;
    }

    // Step 2: takes the province out and erases the borders only it used
    // (no province on the other side, or itself on both sides).
    private static void LiftOut(BorderGraph graph, ProvinceStore store, string provinceId, List<string> removedBorders, List<string> removedPoints)
    {
        List<string> ownBorders = new List<string>();
        foreach (BorderStep side in store.SidesOf(provinceId))
        {
            string? other = store.OwnerOf(new BorderStep(side.BorderId, !side.Reversed));
            if ((other == null || other == provinceId) && !ownBorders.Contains(side.BorderId))
            {
                ownBorders.Add(side.BorderId);
            }
        }

        store.Remove(provinceId);
        foreach (string borderId in ownBorders)
        {
            RemoveBorderAndLonePoints(graph, borderId, removedPoints);
            removedBorders.Add(borderId);
        }
    }

    // Step 4, "neighbours win": erases the new pieces that lie inside an
    // existing province. A piece of the new outline is recognised by every
    // one of its positions lying on the outline (within the snap distance,
    // since AddLine may bend the line that far to reach a junction); the
    // other added borders are pieces of existing borders that were cut.
    private static List<string> EraseInsideNeighbours(BorderGraph graph, ProvinceStore store, IReadOnlyList<string> addedIds,
        List<Position> outline, double snapDistance, List<string> removedPoints)
    {
        List<string> erased = new List<string>();
        foreach (string borderId in addedIds)
        {
            List<Position> line = graph.FullLine(graph.GetBorder(borderId));
            if (!AllOnOutline(line, outline, snapDistance))
            {
                continue;
            }

            // The middle of the piece's longest segment: away from its ends,
            // which lie on other borders. The store still holds the
            // neighbours as they were, so this asks "whose land is this?".
            // A piece lying ON the neighbour's outline is a piece of the
            // neighbour's own border (the outline ran along it): it stays.
            Position middle = MiddleOfLongestSegment(line);
            string? owner = store.FindAt(middle);
            if (owner != null && !IsOnOutlines(store.OutlinesOf(owner), middle, snapDistance * OnOutlineFraction))
            {
                RemoveBorderAndLonePoints(graph, borderId, removedPoints);
                erased.Add(borderId);
            }
        }

        return erased;
    }

    // Step 5: the touched areas are those along the remaining new or changed
    // borders, and along any side of a province whose border was cut.
    private static ProvinceChanges GiveAreas(BorderGraph graph, ProvinceStore store, Province moved, AddLineResult drawn,
        List<string> erasedPieces, List<string> removedBorders, List<string> removedPoints, Func<Face, Position, bool> goesToMoved)
    {
        HashSet<string> touched = new HashSet<string>(StringComparer.Ordinal);
        List<string> added = new List<string>();
        foreach (string id in drawn.AddedBorderIds)
        {
            if (!erasedPieces.Contains(id))
            {
                touched.Add(id);
                added.Add(id);
            }
        }

        touched.UnionWith(drawn.ChangedBorderIds);
        HashSet<string> affected = new HashSet<string>(StringComparer.Ordinal);
        List<string> oldBorderIds = new List<string>(drawn.ChangedBorderIds);
        oldBorderIds.AddRange(drawn.RemovedBorderIds);
        foreach (string borderId in oldBorderIds)
        {
            AddOwner(store, affected, new BorderStep(borderId, false));
            AddOwner(store, affected, new BorderStep(borderId, true));
        }

        FaceLayout layout = FaceFinder.Find(graph);
        List<Face> faces = ProvinceUpdater.TouchedFaces(layout, step =>
        {
            string? owner = store.OwnerOf(step);
            return touched.Contains(step.BorderId) || (owner != null && affected.Contains(owner));
        });
        AddLineResult report = new AddLineResult(added, drawn.ChangedBorderIds, removedBorders, drawn.AddedPointIds);
        return ProvinceUpdater.Apply(graph, store, faces, affected, null, report, removedPoints, moved, goesToMoved);
    }

    private static bool IsOnOutlines(IReadOnlyList<IReadOnlyList<Position>> outlines, Position where, double tolerance)
    {
        foreach (IReadOnlyList<Position> outline in outlines)
        {
            // Stored outlines do not repeat their first position: close them here.
            List<Position> closed = new List<Position>(outline);
            closed.Add(outline[0]);
            if (OutlineFitter.DistanceToOutline(closed, where) <= tolerance)
            {
                return true;
            }
        }

        return false;
    }

    private static bool AllOnOutline(List<Position> line, List<Position> outline, double tolerance)
    {
        foreach (Position p in line)
        {
            if (OutlineFitter.DistanceToOutline(outline, p) > tolerance)
            {
                return false;
            }
        }

        return true;
    }

    private static Position MiddleOfLongestSegment(List<Position> line)
    {
        int longest = 0;
        for (int i = 1; i + 1 < line.Count; i++)
        {
            if (SegmentMath.Distance(line[i], line[i + 1]) > SegmentMath.Distance(line[longest], line[longest + 1]))
            {
                longest = i;
            }
        }

        return SegmentMath.PointAt(line[longest], line[longest + 1], 0.5);
    }

    private static void AddOwner(ProvinceStore store, HashSet<string> owners, BorderStep step)
    {
        string? owner = store.OwnerOf(step);
        if (owner != null)
        {
            owners.Add(owner);
        }
    }

    private static void RemoveBorderAndLonePoints(BorderGraph graph, string borderId, List<string> removedPoints)
    {
        Border border = graph.GetBorder(borderId);
        graph.RemoveBorder(borderId);
        foreach (string pointId in new[] { border.StartPointId, border.EndPointId })
        {
            if (graph.HasPoint(pointId) && graph.DegreeOf(pointId) == 0)
            {
                graph.RemovePoint(pointId);
                removedPoints.Add(pointId);
            }
        }
    }
}
