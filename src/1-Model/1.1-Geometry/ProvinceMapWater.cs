// ProvinceMapWater.cs
//
// WHAT: the fourth part of the ProvinceMap class ("partial class": one
// class written in several files): what rivers need (step 7b):
//   - the outlines of a province (to find the pieces inside a water channel);
//   - removing a province while keeping its borders (its area becomes
//     water, like a lake or the sea);
//   - an inner recording: the record of ONE part of a running command
//     (the carving of a water channel), so that this part can be put back
//     later, by a later command;
//   - putting such a record back, but only if nothing it names has changed
//     since.
//
// WHY A SEPARATE FILE: the other parts are near the 300-line limit.
//
// As with every edit of a ProvinceMap, the app calls RemoveProvince and
// PutBackIfUnchanged only through commands (subset 1.5), which record them.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Province map: the parts used by rivers (see the file header).</summary>
public sealed partial class ProvinceMap
{
    /// <summary>The outlines of a province: its outer edge first, then its holes.</summary>
    /// <param name="provinceId">An existing province's ID.</param>
    /// <returns>Closed outlines (the last position repeats the first).</returns>
    public IReadOnlyList<IReadOnlyList<Position>> OutlinesOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        return store.OutlinesOf(provinceId);
    }

    /// <summary>
    /// Removes a province but keeps its borders: its area becomes an empty
    /// area (water, like a lake), as allowed by the file format.
    /// Example: the pieces of land inside a river's water channel.
    /// </summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>Null when done; otherwise why not, in plain words.</returns>
    public string? RemoveProvince(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!store.Has(provinceId))
        {
            return "This province no longer exists.";
        }

        store.Remove(provinceId);
        return null;
    }

    /// <summary>
    /// Starts recording one part of the running edit (an "inner" recording).
    /// Everything is still recorded in the running recording too.
    /// End it with <see cref="StopInnerRecording"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">When no recording is running.</exception>
    public void StartInnerRecording()
    {
        EditJournal outer = graph.Journal ?? throw new InvalidOperationException("An inner recording needs a running recording.");
        EditJournal inner = new EditJournal(outer);
        graph.Journal = inner;
        store.Journal = inner;
    }

    /// <summary>Ends the inner recording; the running recording goes on.</summary>
    /// <returns>The elements touched during the inner recording, as they were before it.</returns>
    /// <exception cref="InvalidOperationException">When no inner recording is running.</exception>
    public ElementStates StopInnerRecording()
    {
        EditJournal inner = graph.Journal ?? throw new InvalidOperationException("No recording is running.");
        EditJournal outer = inner.Outer ?? throw new InvalidOperationException("No inner recording is running.");
        graph.Journal = outer;
        store.Journal = outer;
        return inner.ToStates();
    }

    /// <summary>
    /// Puts recorded elements back to their "before" states, but only if
    /// every one of them is still exactly in its "after" state: otherwise a
    /// later edit has built on them, and putting them back could break the
    /// map. Example: filling a river's water channel again.
    /// </summary>
    /// <param name="before">The elements before the recorded edit.</param>
    /// <param name="after">The same elements just after it.</param>
    /// <returns>Null when done; otherwise why not, in plain words (nothing is changed then).</returns>
    public string? PutBackIfUnchanged(ElementStates before, ElementStates after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (!ElementStates.AreSame(after, CurrentStatesOf(after)))
        {
            return "The map around it was changed since.";
        }

        // A later line may also have been joined to one of the recorded
        // points without changing it: then the point cannot be removed.
        foreach (KeyValuePair<string, MapPoint?> entry in after.Points)
        {
            if (entry.Value == null)
            {
                continue;
            }

            foreach (string borderId in graph.BorderIdsAt(entry.Key))
            {
                if (!after.Borders.ContainsKey(borderId))
                {
                    return "A line was joined to it since.";
                }
            }
        }

        // Every element named is as the recorded edit left it, so going
        // back is exactly an undo of that edit. While a command runs, the
        // low-level changes below are recorded like any other edit.
        StateRestorer.Restore(graph, store, before);
        return null;
    }
}
