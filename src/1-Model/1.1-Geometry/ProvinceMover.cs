// ProvinceMover.cs
//
// WHAT: moves a province to another place on the map, and can "fit" it to
// the borders of the provinces it lands next to (step 6b).
//
// HOW, in six steps:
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
//      thin gaps along the outline (every corner, and the middle, within the
//      fit distance of it) join the moved province too. Pieces of it that
//      touch are merged into one (ProvinceMoverPieces.cs). Other empty areas
//      stay empty.
//   6. Clean up: a piece of the new outline that no province uses on either
//      side (a stray line between two empty slivers) is erased
//      (ProvinceMoverCleanUp.cs).
//
// STEP 10b BUG (found with a map of the project owner): where the moved
// outline runs within the snap distance along a neighbour's border, the
// border graph keeps ONE line for both (DuplicateFinder.cs), with the moved
// outline's positions. That piece could then lie a hair inside the
// neighbour, so step 4 erased it as "running through the neighbour": the
// neighbour's ring was broken, the neighbour vanished, and its remaining
// borders were left as lone (orange) lines. A piece now stays when the
// whole piece (its positions and points along each segment) lies within
// the snap distance of the neighbour's outline: it IS the border between
// the two. Known limit: a neighbour narrower than twice the snap distance
// (8 screen pixels each side) can be crossed by such a piece and is then
// cut, instead of being left whole.
//
// STEP 10c: the steps are now written once, for a whole group of
// provinces (ProvinceGroupMover.cs); a single move is a group of one. The
// group's checks (CheckShapes, VanishedProvince) are at the end of this file.
//
// WHY "NEIGHBOURS WIN": a province is usually moved to fill a gap or to sit
// against a coast; cutting into the neighbours would silently change
// provinces the user did not touch. If nothing of the province remains
// (dropped entirely on other provinces), the move is refused.
//
// Provinces with holes (a lake, or an island province inside): the holes
// move with the province (fix after 0.41.0). What lies in a hole moves
// only if it is selected too; otherwise it stays where it is, and keeps
// its land as any other neighbour does. The
// recipes of the moved borders are not moved with them (the borders are
// new); the moved coast keeps its shape, only not its recipe.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Moves a province, optionally fitting it to its new neighbours (see the file header).</summary>
internal static partial class ProvinceMover
{
    // A position closer than this share of the snap distance to an outline
    // counts as lying on it. Junctions are placed exactly on existing
    // borders, so pieces of them lie on their old outline to within rounding.
    private const double OnOutlineFraction = 0.001;

    // At most this many points are checked along one segment of a piece
    // (AllOnOutlines, ProvinceMoverPieces.cs), so a check stays fast at any zoom.
    private const int MostChecksPerSegment = 32;

    /// <summary>Moves a province.</summary>
    /// <param name="graph">The map's graph (changed).</param>
    /// <param name="store">The map's provinces (changed).</param>
    /// <param name="provinceId">The province to move.</param>
    /// <param name="offset">How far to move it (X and Y, map units).</param>
    /// <param name="fitDistance">0: no fitting; above 0: how far the outline may be pulled onto nearby borders.</param>
    /// <param name="snapDistance">The snap distance for drawing the new outline, greater than 0.</param>
    /// <returns>
    /// The report. When refused AFTER the map was changed (for example the
    /// province would vanish), the caller must put the map back:
    /// ProvinceMap.MoveProvince and MapEditor both do.
    /// </returns>
    public static ProvinceChanges Move(BorderGraph graph, ProvinceStore store, string provinceId, Position offset,
        double fitDistance, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!store.Has(provinceId))
        {
            throw new ArgumentException($"Province '{provinceId}' does not exist.", nameof(provinceId));
        }

        bool fitting = fitDistance > 0;
        if (offset.X == 0 && offset.Y == 0 && !fitting)
        {
            return ProvinceChanges.Refused("The province was not moved.");
        }

        Province province = store.Get(provinceId);
        // Step 1. The outline, shifted. Steps 2 to 5 are those of a group
        // with one province (ProvinceGroupMover.cs). Fitting in place with
        // no border near enough is refused: rebuilding the borders would
        // only give them new IDs (and lose their recipes).
        // Its holes (a lake, an island inside) move with it.
        List<Position> shifted = Shifted(FaceCycle.OutlineOf(graph, province.Rings[0].Steps), offset);
        List<List<Position>> holes = new List<List<Position>>();
        for (int r = 1; r < province.Rings.Count; r++)
        {
            holes.Add(Shifted(FaceCycle.OutlineOf(graph, province.Rings[r].Steps), offset));
        }

        ShapeToPlace shape = new ShapeToPlace(provinceId, shifted, province.Name, province.Extras, holes);
        bool inPlace = offset.X == 0 && offset.Y == 0;
        return Place(graph, store, new[] { shape }, fitDistance, snapDistance, inPlace, new Dictionary<string, string>(StringComparer.Ordinal));
    }

    // Step 4, "neighbours win": erases the new pieces that lie inside an
    // existing province. A piece of the new outline is recognised by every
    // one of its positions lying on the outline (within the snap distance,
    // since AddLine may bend the line that far to reach a junction); the
    // other added borders are pieces of existing borders that were cut.
    private static List<string> EraseInsideNeighbours(BorderGraph graph, ProvinceStore store, IReadOnlyList<string> addedIds,
        List<List<Position>> outlines, double snapDistance, List<string> removedPoints)
    {
        List<string> erased = new List<string>();
        List<BoundingBox> boxes = BoxesAround(outlines, snapDistance);
        foreach (string borderId in addedIds)
        {
            List<Position> line = graph.FullLine(graph.GetBorder(borderId));
            if (!OnOneOutline(line, outlines, boxes, snapDistance))
            {
                continue;
            }

            // The middle of the piece's longest segment: away from its ends,
            // which lie on other borders. The store still holds the
            // neighbours as they were, so this asks "whose land is this?".
            // A piece lying ON the neighbour's outline is a piece of the
            // neighbour's own border (the outline ran along it): it stays.
            // Its middle is tested exactly, and the whole piece within the
            // snap distance (step 10b bug, see the file header).
            Position middle = MiddleOfLongestSegment(line);
            string? owner = store.FindAt(middle);
            if (owner == null)
            {
                continue;
            }

            List<List<Position>> ownerOutlines = ClosedOutlines(store.OutlinesOf(owner));
            if (!IsOnOutlines(ownerOutlines, middle, snapDistance * OnOutlineFraction)
                && !AllOnOutlines(ownerOutlines, line, snapDistance))
            {
                RemoveBorderAndLonePoints(graph, borderId, removedPoints);
                erased.Add(borderId);
            }
        }

        return erased;
    }

    // Step 5: the touched areas are those along the remaining new or changed
    // borders, and along any side of a province whose border was cut.
    private static ProvinceChanges GiveAreas(BorderGraph graph, ProvinceStore store, AddLineResult drawn,
        List<string> erasedPieces, List<string> removedBorders, List<string> removedPoints, ClaimRules rules)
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
        return ProvinceUpdater.Apply(graph, store, faces, affected, report, removedPoints, rules);
    }

    // Step 5's last check: why the edit is refused when a province of the
    // group got no land at all, or null when every one is still there.
    private static string? VanishedProvince(ProvinceStore store, IReadOnlyList<ShapeToPlace> shapes, List<Province> records)
    {
        for (int i = 0; i < shapes.Count; i++)
        {
            if (!store.Has(shapes[i].ProvinceId))
            {
                string name = records[i].Name;
                return shapes.Count == 1
                    ? "Nothing of the province would remain there: other provinces cover that place."
                    : "One of the provinces would be completely covered by other provinces there" + (name.Length > 0 ? " (" + name + ")." : ".");
            }
        }

        return null;
    }

    // Problems found before anything is changed: no shape, or an ID used
    // twice. (A province with a hole used to be refused here; since the
    // fix after 0.41.0 its holes move with it, see ShapeToPlace.cs.)
    private static string? CheckShapes(ProvinceStore store, IReadOnlyList<ShapeToPlace> shapes)
    {
        if (shapes.Count == 0)
        {
            return "No province to place.";
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (ShapeToPlace shape in shapes)
        {
            if (!seen.Add(shape.ProvinceId))
            {
                return "The same province was given twice.";
            }
        }

        return null;
    }

    // The positions moved by the offset, in a new list.
    private static List<Position> Shifted(IEnumerable<Position> positions, Position offset)
    {
        List<Position> moved = new List<Position>();
        foreach (Position p in positions)
        {
            moved.Add(new Position(p.X + offset.X, p.Y + offset.Y));
        }

        return moved;
    }
}
