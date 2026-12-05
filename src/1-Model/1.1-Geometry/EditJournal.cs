// EditJournal.cs
//
// WHAT: while an edit runs, remembers every element the edit touches, as
// it was BEFORE the edit touched it (or "nothing", if the edit created it).
//
// WHY: undo (step 4) needs the old state of everything an edit changed.
// Rather than ask each algorithm (adding a line, splitting provinces,
// merging) to report what it is about to change, the few low-level methods
// that really change the map (BorderGraph.AddPoint, RemovePoint, PutBorder,
// RemoveBorder; ProvinceStore.Add, Remove) tell the journal first. So a new
// algorithm added later is recorded too, without anyone having to remember.
// Only the FIRST time an ID is seen counts: that is its state before the edit.
//
// INNER JOURNALS (step 7b): a command sometimes needs the record of one
// part of its own work (a river's water channel, so that it can be filled
// again later). An inner journal is started inside the running one: every
// element it is told about is also passed on to the outer journal, so the
// whole command's undo step stays complete.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Remembers the elements an edit touches, as they were before (see the file header).</summary>
internal sealed class EditJournal
{
    private readonly Dictionary<string, MapPoint?> points = new Dictionary<string, MapPoint?>(StringComparer.Ordinal);
    private readonly Dictionary<string, Border?> borders = new Dictionary<string, Border?>(StringComparer.Ordinal);
    private readonly Dictionary<string, Province?> provinces = new Dictionary<string, Province?>(StringComparer.Ordinal);

    /// <summary>Creates a journal.</summary>
    /// <param name="outer">The journal this one runs inside (it is told everything too), or null.</param>
    public EditJournal(EditJournal? outer = null)
    {
        Outer = outer;
    }

    /// <summary>The journal this one runs inside, or null.</summary>
    public EditJournal? Outer { get; }

    /// <summary>Records a point's state, unless it was already recorded. Call BEFORE changing it.</summary>
    /// <param name="pointId">The point's ID.</param>
    /// <param name="current">The point now, or null if it does not exist yet.</param>
    public void RememberPoint(string pointId, MapPoint? current)
    {
        points.TryAdd(pointId, current);
        Outer?.RememberPoint(pointId, current);
    }

    /// <summary>Records a border's state, unless it was already recorded. Call BEFORE changing it.</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <param name="current">The border now, or null if it does not exist yet.</param>
    public void RememberBorder(string borderId, Border? current)
    {
        borders.TryAdd(borderId, current);
        Outer?.RememberBorder(borderId, current);
    }

    /// <summary>Records a province's state, unless it was already recorded. Call BEFORE changing it.</summary>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="current">The province now, or null if it does not exist yet.</param>
    public void RememberProvince(string provinceId, Province? current)
    {
        provinces.TryAdd(provinceId, current);
        Outer?.RememberProvince(provinceId, current);
    }

    /// <summary>Everything recorded so far: the states before the edit.</summary>
    /// <returns>A new record.</returns>
    public ElementStates ToStates()
    {
        return new ElementStates(points, borders, provinces);
    }
}
