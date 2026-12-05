// ProvinceMapUndo.cs
//
// WHAT: the second half of the ProvinceMap class ("partial class": C# lets
// one class be written in two files): recording which elements an edit
// touches, and putting them back. This is what undo and redo are built on
// (the commands of subset 1.5 use it).
//
// WHY A SECOND FILE: ProvinceMap.cs holds the edits themselves; keeping
// undo apart keeps both files short and each about one thing.
//
// How it works, in three calls:
//   StartRecording();                 every low-level change is now noted
//   ... AddLine or MergeProvinces ...
//   before = StopRecording();          the touched elements, as they were
//   after = CurrentStatesOf(before);   the same elements, as they are now
// Undo is RestoreStates(before); redo is RestoreStates(after).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Recording and restoring for undo (see the file header and ProvinceMap.cs).</summary>
public sealed partial class ProvinceMap
{
    /// <summary>
    /// Starts remembering every element the following edits touch, as it
    /// was before (for undo). Example: StartRecording(); AddLine(...);
    /// ElementStates before = StopRecording();
    /// </summary>
    /// <exception cref="InvalidOperationException">When a recording is already running.</exception>
    public void StartRecording()
    {
        if (graph.Journal != null)
        {
            throw new InvalidOperationException("A recording is already running.");
        }

        EditJournal journal = new EditJournal();
        graph.Journal = journal;
        store.Journal = journal;
    }

    /// <summary>Stops the recording started by <see cref="StartRecording"/>.</summary>
    /// <returns>The touched elements as they were before (null: did not exist).</returns>
    /// <exception cref="InvalidOperationException">When no recording is running.</exception>
    public ElementStates StopRecording()
    {
        EditJournal journal = graph.Journal ?? throw new InvalidOperationException("No recording is running.");
        graph.Journal = null;
        store.Journal = null;
        return journal.ToStates();
    }

    /// <summary>The current state of the elements named in a record (same IDs, values as they are now).</summary>
    /// <param name="sameIds">A record whose IDs are wanted.</param>
    /// <returns>A new record: each ID with its element now, or null when it does not exist.</returns>
    public ElementStates CurrentStatesOf(ElementStates sameIds)
    {
        ArgumentNullException.ThrowIfNull(sameIds);
        Dictionary<string, MapPoint?> points = new Dictionary<string, MapPoint?>(StringComparer.Ordinal);
        Dictionary<string, Border?> borders = new Dictionary<string, Border?>(StringComparer.Ordinal);
        Dictionary<string, Province?> provinces = new Dictionary<string, Province?>(StringComparer.Ordinal);
        foreach (string id in sameIds.Points.Keys)
        {
            points.Add(id, graph.HasPoint(id) ? graph.GetPoint(id) : null);
        }

        foreach (string id in sameIds.Borders.Keys)
        {
            borders.Add(id, graph.HasBorder(id) ? graph.GetBorder(id) : null);
        }

        foreach (string id in sameIds.Provinces.Keys)
        {
            provinces.Add(id, store.Has(id) ? store.Get(id) : null);
        }

        return new ElementStates(points, borders, provinces);
    }

    /// <summary>
    /// Puts elements back to recorded states: the heart of undo and redo
    /// (see StateRestorer.cs). Only the elements named are touched.
    /// </summary>
    /// <param name="target">States from StopRecording or CurrentStatesOf, on this map.</param>
    /// <returns>What changed, for the renderer.</returns>
    /// <exception cref="InvalidOperationException">When a recording is running.</exception>
    public ProvinceChanges RestoreStates(ElementStates target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (graph.Journal != null)
        {
            throw new InvalidOperationException("Cannot restore while a recording is running.");
        }

        ElementStates now = CurrentStatesOf(target);
        StateRestorer.Restore(graph, store, target);
        return ElementStates.Compare(now, target);
    }
}
