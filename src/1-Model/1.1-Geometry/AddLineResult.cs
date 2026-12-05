// AddLineResult.cs
//
// WHAT: the report of one BorderGraph.AddLine call: which borders and points
// it added, changed or removed.
//
// WHY: later steps need to know exactly what moved. Step 2b updates the
// provinces around changed borders, step 3 redraws only those, and step 4
// turns the change into an undoable command. Every list is sorted by ID so
// the same drawing always gives the same report.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// What one added line changed. Example: a line drawn across one existing
/// border gives 3 added borders (the drawn line's two halves and the second
/// half of the crossed border), 1 changed border (the crossed border's first
/// half, which keeps its ID) and 3 added points (the crossing and the line's two ends).
/// </summary>
public sealed class AddLineResult
{
    /// <summary>Creates a report. Every list is copied and sorted by ID.</summary>
    /// <param name="addedBorderIds">Borders that did not exist before.</param>
    /// <param name="changedBorderIds">Borders that kept their ID but got a new line or new ends.</param>
    /// <param name="removedBorderIds">Borders that no longer exist.</param>
    /// <param name="addedPointIds">Junction points that did not exist before.</param>
    /// <param name="refused">True when the line could not be added cleanly and nothing was changed.</param>
    public AddLineResult(
        IEnumerable<string> addedBorderIds,
        IEnumerable<string> changedBorderIds,
        IEnumerable<string> removedBorderIds,
        IEnumerable<string> addedPointIds,
        bool refused = false)
    {
        WasRefused = refused;
        AddedBorderIds = Sorted(addedBorderIds);
        ChangedBorderIds = Sorted(changedBorderIds);
        RemovedBorderIds = Sorted(removedBorderIds);
        AddedPointIds = Sorted(addedPointIds);
    }

    /// <summary>Borders that did not exist before the line was added.</summary>
    public IReadOnlyList<string> AddedBorderIds { get; }

    /// <summary>Borders that kept their ID but whose line or ends changed (for example the first half of a split border).</summary>
    public IReadOnlyList<string> ChangedBorderIds { get; }

    /// <summary>Borders that existed before and no longer exist.</summary>
    public IReadOnlyList<string> RemovedBorderIds { get; }

    /// <summary>Junction points that did not exist before. Existing points are never moved or removed.</summary>
    public IReadOnlyList<string> AddedPointIds { get; }

    /// <summary>
    /// True when the line could not be added without leaving two borders
    /// crossing without a junction (a very rare tangle of snapped positions).
    /// The graph is then left exactly as it was, and the drawing tools can
    /// ask the user to draw the line again, perhaps zoomed in.
    /// </summary>
    public bool WasRefused { get; }

    /// <summary>True when the line changed nothing (for example a line drawn exactly over an existing border).</summary>
    public bool ChangedNothing
    {
        get
        {
            return AddedBorderIds.Count == 0 && ChangedBorderIds.Count == 0
                && RemovedBorderIds.Count == 0 && AddedPointIds.Count == 0;
        }
    }

    private static List<string> Sorted(IEnumerable<string> ids)
    {
        List<string> list = new List<string>(ids);
        list.Sort(string.CompareOrdinal);
        return list;
    }
}
