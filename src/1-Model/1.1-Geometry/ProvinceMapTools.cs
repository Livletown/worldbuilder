// ProvinceMapTools.cs
//
// WHAT: the third part of the ProvinceMap class ("partial class": one class
// written in several files): the edits and questions added in step 6b,
// "Drawing tools v2":
//   - lone borders (lines with no province on either side) and loose ends,
//     so the screen can show lines that still need closing;
//   - the border under a position, and erasing borders (the eraser);
//   - moving a province, optionally fitting it to its neighbours;
//   - (step 7) renaming a province.
//
// WHY A SEPARATE FILE: ProvinceMap.cs holds the core (drawing and merging)
// and is near the 300-line limit. The algorithms themselves are in
// BorderFinder.cs, BorderEraser.cs and ProvinceMover.cs.
//
// As with every edit of a ProvinceMap, the app calls EraseBorders and
// MoveProvince only through commands (subset 1.5), which record them for undo.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Step 6b edits and questions of a province map (see the file header).</summary>
public sealed partial class ProvinceMap
{
    /// <summary>
    /// The borders that have no province on either side, for example a line
    /// drawn in empty space that does not close an area yet. Sorted by ID.
    /// </summary>
    /// <returns>A new list of border IDs.</returns>
    public List<string> FindLoneBorderIds()
    {
        return BorderFinder.FindLone(graph, store);
    }

    /// <summary>
    /// How many border ends meet at a junction point. 1 means a loose end:
    /// a line that stops there without joining anything.
    /// </summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>The number of border ends (a loop border counts twice).</returns>
    public int BorderCountAt(string pointId)
    {
        return graph.DegreeOf(pointId);
    }

    /// <summary>The area a province covers, its holes left out.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>The area, in square map units. Example: 10000 for a square 100 wide.</returns>
    public double AreaOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        return store.TwiceAreaOf(provinceId) / 2;
    }

    /// <summary>
    /// Gives a province a new name (step 7). Only its name changes. Call it
    /// only through a command (RenameProvinceCommand in 1.5), for undo.
    /// </summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="name">The new name; may be empty (a province without a name).</param>
    /// <returns>Null when renamed; otherwise why not, in plain words.</returns>
    public string? RenameProvince(string provinceId, string name)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(name);
        if (!store.Has(provinceId))
        {
            return "This province no longer exists.";
        }

        if (store.Get(provinceId).Name == name)
        {
            return "The province already has this name.";
        }

        store.Rename(provinceId, name);
        return null;
    }

    /// <summary>Finds a junction point by ID.</summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>The point.</returns>
    public MapPoint GetPoint(string pointId)
    {
        return graph.GetPoint(pointId);
    }

    /// <summary>The border nearest to a position, if one lies within the distance (for the eraser).</summary>
    /// <param name="where">The position, in map units.</param>
    /// <param name="distance">How far to look, in map units, greater than 0.</param>
    /// <returns>The border's ID, or null when none is that near.</returns>
    public string? FindBorderNear(Position where, double distance)
    {
        return BorderFinder.FindNearest(graph, where, distance);
    }

    /// <summary>Every border (or lone line) that comes within the distance of a position, sorted by ID.</summary>
    /// <param name="where">The centre, for example under the eraser's brush.</param>
    /// <param name="distance">The radius in map units, greater than 0.</param>
    /// <returns>A new list of border IDs (empty when none is that near).</returns>
    public List<string> FindBordersNear(Position where, double distance)
    {
        return BorderFinder.FindAllNear(graph, where, distance);
    }

    /// <summary>
    /// Erases borders. Two provinces separated by an erased border become
    /// one (the larger keeps its ID and name); a province whose coast is
    /// erased disappears and leaves its other borders as lone lines.
    /// See BorderEraser.cs.
    /// </summary>
    /// <param name="borderIds">The borders; IDs that do not exist are ignored.</param>
    /// <param name="givingWay">Provinces that never keep their ID when joined with one not in this set, even when larger; null for none.</param>
    /// <returns>What changed; refused (nothing changed) when none of the borders exists.</returns>
    public ProvinceChanges EraseBorders(IEnumerable<string> borderIds, IReadOnlySet<string>? givingWay = null)
    {
        return BorderEraser.Erase(graph, store, borderIds, givingWay);
    }

    /// <summary>
    /// Moves a province; it keeps its ID and name. It never takes land from
    /// other provinces (it fills only empty space). See ProvinceMover.cs.
    /// </summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <param name="offset">How far to move it, in map units (X to the right, Y down).</param>
    /// <param name="fitDistance">0 for no fitting; otherwise gaps and overlaps narrower than this, in map units, are closed against the neighbours.</param>
    /// <param name="snapDistance">The snap distance for the new outline, greater than 0.</param>
    /// <returns>What changed; refused (the map is then unchanged) for example when nothing of the province would remain.</returns>
    /// <exception cref="ArgumentException">When the province does not exist.</exception>
    public ProvinceChanges MoveProvince(string provinceId, Position offset, double fitDistance, double snapDistance)
    {
        // A move refused half-way has already changed the map. Inside a
        // command, MapEditor puts it back; called directly, this method
        // records the move itself and puts it back.
        bool ownRecording = graph.Journal == null;
        if (ownRecording)
        {
            StartRecording();
        }

        ProvinceChanges changes;
        try
        {
            changes = ProvinceMover.Move(graph, store, provinceId, offset, fitDistance, snapDistance);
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

        return changes;
    }
}
