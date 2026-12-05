// ProvinceMapReshaping.cs
//
// WHAT: another part of the ProvinceMap class ("partial class": one class
// written in several files): reshaping borders in place (step 10e, the Edit
// shape tool). Junction points move and borders get new lines, but every
// point, border and province keeps its ID, and no province gains or loses
// a border. The algorithm is in BorderReshaper.cs.
//
// WHY A SEPARATE FILE: ProvinceMap.cs and ProvinceMapTools.cs are near the
// 300-line limit.
//
// As with every edit of a ProvinceMap, the app calls ReshapeBorders only
// through a command (ReshapeBordersCommand, subset 1.5), recorded for undo.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Reshaping borders in place (see the file header).</summary>
public sealed partial class ProvinceMap
{
    /// <summary>
    /// Moves junction points and gives borders new lines, keeping every ID
    /// and every province's list of borders. Shared borders stay shared:
    /// a border is stored once, so both its provinces change with it.
    /// Refused (the map is then unchanged) when a border would cross or
    /// touch another, a junction would land on another, or a province would
    /// no longer go round the same area.
    /// </summary>
    /// <param name="reshape">The points to move and the new lines.</param>
    /// <param name="touchDistance">Closer than this, in map units, counts as touching (above 0;
    /// the app uses the fine snap distance, so styled details stay possible).</param>
    /// <returns>What changed, or why it was refused.</returns>
    /// <exception cref="ArgumentException">When the touch distance is not a positive number.</exception>
    public ProvinceChanges ReshapeBorders(BorderReshape reshape, double touchDistance)
    {
        ArgumentNullException.ThrowIfNull(reshape);
        if (!double.IsFinite(touchDistance) || touchDistance <= 0)
        {
            throw new ArgumentException("The touch distance must be above 0.", nameof(touchDistance));
        }

        if (reshape.IsEmpty)
        {
            return ProvinceChanges.Refused("Nothing to change.");
        }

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
            changes = BorderReshaper.Reshape(graph, store, reshape, touchDistance);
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

    /// <summary>True if a junction point with this ID exists.</summary>
    /// <param name="pointId">The ID.</param>
    /// <returns>True if found.</returns>
    public bool HasPoint(string pointId)
    {
        ArgumentNullException.ThrowIfNull(pointId);
        return graph.HasPoint(pointId);
    }

    /// <summary>The IDs of the borders ending at a junction point (a loop is listed twice), sorted.</summary>
    /// <param name="pointId">An existing point's ID.</param>
    /// <returns>A new sorted list.</returns>
    public IReadOnlyList<string> BorderIdsAt(string pointId)
    {
        ArgumentNullException.ThrowIfNull(pointId);
        return graph.BorderIdsAt(pointId);
    }
}
