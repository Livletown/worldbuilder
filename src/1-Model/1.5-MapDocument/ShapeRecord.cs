// ShapeRecord.cs
//
// WHAT: the record of one change of province shapes: the touched elements
// before and just after it. Kept by a river whose water channel was carved,
// so that the channel can be filled again later (by switching Channel off).
//
// WHY: a channel removes land. Giving it back exactly (the same provinces,
// names and values) is only possible from a record. The record is kept in
// memory only, not in the file: after the map is opened again, a channel
// can no longer be filled by switching it off (Undo or the pen still can).

using System;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.MapDocument;

/// <summary>The elements a change touched, before and after it (see the file header).</summary>
public sealed class ShapeRecord
{
    /// <summary>Creates a record.</summary>
    /// <param name="before">The touched elements before the change.</param>
    /// <param name="after">The same elements just after it.</param>
    public ShapeRecord(ElementStates before, ElementStates after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        Before = before;
        After = after;
    }

    /// <summary>The touched elements before the change.</summary>
    public ElementStates Before { get; }

    /// <summary>The same elements just after it.</summary>
    public ElementStates After { get; }
}
