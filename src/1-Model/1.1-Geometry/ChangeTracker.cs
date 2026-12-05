// ChangeTracker.cs
//
// WHAT: the bookkeeping of one AddLine call: remembers every border as it
// was before the call touched it, and every junction the call created.
//
// WHY: three things need this record.
//   1. The report (AddLineResult): what was added, changed, removed.
//   2. Joining borders back (BorderJoiner.cs), which prefers to keep the ID
//      of a border that existed before.
//   3. Undoing the whole call. If a line cannot be added cleanly (see
//      LineAdder.cs, step 4b), the graph is put back exactly as it was, so
//      the network is never left broken: a line is added completely or not
//      at all.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Records the changes of one AddLine call (see the file header).</summary>
internal sealed class ChangeTracker
{
    private readonly BorderGraph graph;

    // For every border touched: how it was before (null if it did not exist).
    private readonly Dictionary<string, Border?> bordersBefore = new Dictionary<string, Border?>(StringComparer.Ordinal);
    private readonly List<string> createdPointIds = new List<string>();

    /// <summary>Starts an empty record for the graph.</summary>
    /// <param name="graph">The graph being changed.</param>
    public ChangeTracker(BorderGraph graph)
    {
        this.graph = graph;
    }

    /// <summary>The junctions created so far, in creation order.</summary>
    public IReadOnlyList<string> CreatedPointIds
    {
        get { return createdPointIds; }
    }

    /// <summary>Records a newly created junction.</summary>
    /// <param name="pointId">Its ID.</param>
    public void PointCreated(string pointId)
    {
        createdPointIds.Add(pointId);
    }

    /// <summary>Records a border's current state. Must be called BEFORE the border is changed, removed or created.</summary>
    /// <param name="borderId">The border's ID.</param>
    public void RememberBorder(string borderId)
    {
        if (!bordersBefore.ContainsKey(borderId))
        {
            bordersBefore.Add(borderId, graph.HasBorder(borderId) ? graph.GetBorder(borderId) : null);
        }
    }

    /// <summary>True if the border existed before this call (touched or not).</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>True if it was there before.</returns>
    public bool WasThereBefore(string borderId)
    {
        return !bordersBefore.TryGetValue(borderId, out Border? before) || before != null;
    }

    /// <summary>Puts the graph back exactly as it was before the call.</summary>
    public void UndoAll()
    {
        foreach (string borderId in bordersBefore.Keys)
        {
            if (graph.HasBorder(borderId))
            {
                graph.RemoveBorder(borderId);
            }
        }

        // Old borders only end at old points, which are never removed.
        foreach (Border? before in bordersBefore.Values)
        {
            if (before != null)
            {
                graph.PutBorder(before);
            }
        }

        foreach (string pointId in createdPointIds)
        {
            if (graph.HasPoint(pointId))
            {
                graph.RemovePoint(pointId);
            }
        }

        bordersBefore.Clear();
        createdPointIds.Clear();
    }

    /// <summary>Builds the report of what changed.</summary>
    /// <param name="refused">True if the line was refused and everything undone.</param>
    /// <returns>The report.</returns>
    public AddLineResult BuildResult(bool refused)
    {
        List<string> added = new List<string>();
        List<string> changed = new List<string>();
        List<string> removed = new List<string>();
        foreach (KeyValuePair<string, Border?> entry in bordersBefore)
        {
            bool existsNow = graph.HasBorder(entry.Key);
            if (entry.Value == null && existsNow)
            {
                added.Add(entry.Key);
            }
            else if (entry.Value != null && !existsNow)
            {
                removed.Add(entry.Key);
            }
            else if (entry.Value != null && !BorderShapes.HaveSameShape(entry.Value, graph.GetBorder(entry.Key)))
            {
                changed.Add(entry.Key);
            }
        }

        List<string> addedPoints = new List<string>();
        foreach (string pointId in createdPointIds)
        {
            if (graph.HasPoint(pointId))
            {
                addedPoints.Add(pointId);
            }
        }

        return new AddLineResult(added, changed, removed, addedPoints, refused);
    }
}
