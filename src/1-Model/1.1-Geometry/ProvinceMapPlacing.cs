// ProvinceMapPlacing.cs
//
// WHAT: the part of the ProvinceMap class ("partial class": one class
// written in several files) added in step 10c, "Editing tools v3":
//   - PlaceShapes: puts several province outlines on the map at once:
//     existing provinces at a new place (a whole selection moved, scaled
//     or rotated) and new provinces (pasted copies);
//   - TransformedRings: a province's outline and holes after a move,
//     scale or rotation, worked out position by position, with the
//     option of giving some borders a brand new line (a border style
//     generated again at the new size, subset 1.5 decides which).
//
// WHY: moving, scaling, rotating and pasting all come down to "these
// outlines, there, without taking land from other provinces". The
// algorithm is in ProvinceGroupMover.cs.
//
// As with every edit of a ProvinceMap, the app calls PlaceShapes only
// through commands (subset 1.5), which record it for undo.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Placing several outlines at once (see the file header).</summary>
public sealed partial class ProvinceMap
{
    /// <summary>
    /// Places outlines: an outline whose province exists moves that
    /// province there; one with a new ID becomes a new province. Provinces
    /// outside the group never lose land: the outlines fill only empty
    /// space. Refused (nothing changed) when one of them would vanish.
    /// </summary>
    /// <param name="shapes">The outlines; each ID at most once.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise gaps and overlaps narrower than this, in map units, are closed against the neighbours.</param>
    /// <param name="snapDistance">The snap distance for the outlines, greater than 0.</param>
    /// <param name="pieceOrigins">New province ID -> the province of the group it is a piece of (a province split in
    /// two by other land becomes two provinces). Empty when there is no such piece.</param>
    /// <param name="refuseIfNothingFitted">True for "fit in place": refused when no border is near enough to fit to.</param>
    /// <returns>What changed, or why it was refused.</returns>
    public ProvinceChanges PlaceShapes(IReadOnlyList<ShapeToPlace> shapes, double fitDistance, double snapDistance,
        out Dictionary<string, string> pieceOrigins, bool refuseIfNothingFitted = false)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        pieceOrigins = new Dictionary<string, string>(StringComparer.Ordinal);

        // As in MoveProvince: refused half-way, the map was already changed.
        // Inside a command, MapEditor puts it back; otherwise this does.
        bool ownRecording = graph.Journal == null;
        if (ownRecording)
        {
            StartRecording();
        }

        ProvinceChanges changes;
        try
        {
            changes = ProvinceMover.Place(graph, store, shapes, fitDistance, snapDistance, refuseIfNothingFitted, pieceOrigins);
        }
        catch (Exception)
        {
            if (ownRecording)
            {
                RestoreStates(StopRecording());
            }

            throw;
        }

        if (ownRecording)
        {
            ElementStates before = StopRecording();
            if (changes.WasRefused)
            {
                RestoreStates(before);
            }
        }

        if (changes.WasRefused)
        {
            pieceOrigins.Clear();
        }

        return changes;
    }

    /// <summary>
    /// Deletes provinces: their area becomes empty space, and the borders
    /// only they used are erased (borders shared with a province that stays
    /// are kept, since that province still needs them).
    /// </summary>
    /// <param name="provinceIds">The provinces; IDs that do not exist are ignored.</param>
    /// <returns>What changed; refused (nothing changed) when none of them exists.</returns>
    public ProvinceChanges DeleteProvinces(IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        List<string> removedBorders = new List<string>();
        List<string> removedPoints = new List<string>();
        List<string> removed = ProvinceMover.LiftOutAll(graph, store, provinceIds, removedBorders, removedPoints);
        if (removed.Count == 0)
        {
            return ProvinceChanges.Refused("None of these provinces exists.");
        }

        AddLineResult borders = new AddLineResult(new List<string>(), new List<string>(), removedBorders, new List<string>());
        return new ProvinceChanges(new List<string>(), new List<string>(), removed, borders, removedPoints);
    }

    /// <summary>
    /// Every ring of a province after a transform: the outer outline first,
    /// then its holes (a lake, or the edge of an island province inside
    /// it). Each ring lists every junction once and does not repeat its
    /// first position at the end. Moving a province with a hole moves its
    /// holes with it (fix after 0.41.0; this replaces TransformedOutline,
    /// which refused a province with a hole).
    /// Example: <c>map.TransformedRings("pv-a", p => new Position(p.X + 10, p.Y), null)</c>
    /// gives two rings for a lake province with one island.
    /// </summary>
    /// <param name="provinceId">An existing province.</param>
    /// <param name="transform">What happens to every position.</param>
    /// <param name="newLineOf">Optional: for a border ID, a whole new line for it, already transformed, from its
    /// start to its end (or null to transform its present line). Its ends must be the transformed junctions.</param>
    /// <returns>One list per ring, ring 0 being the outer outline.</returns>
    public List<List<Position>> TransformedRings(string provinceId, Func<Position, Position> transform,
        Func<string, List<Position>?>? newLineOf)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(transform);
        List<List<Position>> rings = new List<List<Position>>();
        foreach (ProvinceRing ring in store.Get(provinceId).Rings)
        {
            rings.Add(TransformedRing(ring, transform, newLineOf));
        }

        return rings;
    }

    // One ring, transformed, each junction once (see TransformedRings).
    private List<Position> TransformedRing(ProvinceRing ring, Func<Position, Position> transform,
        Func<string, List<Position>?>? newLineOf)
    {
        List<Position> outline = new List<Position>();
        foreach (BorderStep step in ring.Steps)
        {
            List<Position>? line = newLineOf?.Invoke(step.BorderId);
            if (line == null)
            {
                line = new List<Position>();
                foreach (Position p in graph.FullLine(graph.GetBorder(step.BorderId)))
                {
                    line.Add(transform(p));
                }
            }
            else
            {
                line = new List<Position>(line);
            }

            if (step.Reversed)
            {
                line.Reverse();
            }

            // The last position is the next step's first one: added by that step.
            line.RemoveAt(line.Count - 1);
            outline.AddRange(line);
        }

        return outline;
    }
}
