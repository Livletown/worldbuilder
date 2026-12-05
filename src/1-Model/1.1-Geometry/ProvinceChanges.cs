// ProvinceChanges.cs
//
// WHAT: the report of one edit of a ProvinceMap (a drawn line or a merge):
// which provinces, borders and points were added, changed or removed.
//
// WHY: like AddLineResult (step 2a), it tells later steps exactly what
// moved: the renderer (step 3) redraws only those provinces, and the
// commands (step 4) record what to undo. Every list is sorted by ID, so the
// same edit always gives the same report.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>
/// What one edit changed. Example: a line drawn right across a province
/// gives 1 changed province (the bigger part, which keeps the ID and name)
/// and 1 added province (the smaller part, with a new ID and the same name).
/// </summary>
public sealed class ProvinceChanges
{
    /// <summary>Creates a report. Every list is copied and sorted by ID.</summary>
    /// <param name="addedProvinceIds">Provinces that did not exist before.</param>
    /// <param name="changedProvinceIds">Provinces that kept their ID but got new rings.</param>
    /// <param name="removedProvinceIds">Provinces that no longer exist.</param>
    /// <param name="borders">The border and point changes (for a merge: the removed borders only).</param>
    /// <param name="removedPointIds">Junction points that no longer exist.</param>
    /// <param name="refusal">Null when the edit was made; otherwise why nothing was changed.</param>
    public ProvinceChanges(
        IEnumerable<string> addedProvinceIds,
        IEnumerable<string> changedProvinceIds,
        IEnumerable<string> removedProvinceIds,
        AddLineResult borders,
        IEnumerable<string> removedPointIds,
        string? refusal = null)
    {
        AddedProvinceIds = Sorted(addedProvinceIds);
        ChangedProvinceIds = Sorted(changedProvinceIds);
        RemovedProvinceIds = Sorted(removedProvinceIds);
        Borders = borders;
        RemovedPointIds = Sorted(removedPointIds);
        RefusalReason = refusal;
    }

    /// <summary>Provinces that did not exist before the edit.</summary>
    public IReadOnlyList<string> AddedProvinceIds { get; }

    /// <summary>Provinces that kept their ID and name but whose rings changed.</summary>
    public IReadOnlyList<string> ChangedProvinceIds { get; }

    /// <summary>Provinces that existed before and no longer exist.</summary>
    public IReadOnlyList<string> RemovedProvinceIds { get; }

    /// <summary>Which borders and points were added, changed or removed.</summary>
    public AddLineResult Borders { get; }

    /// <summary>Junction points that no longer exist (only a merge removes points).</summary>
    public IReadOnlyList<string> RemovedPointIds { get; }

    /// <summary>True when nothing was changed because the edit was refused.</summary>
    public bool WasRefused
    {
        get { return RefusalReason != null; }
    }

    /// <summary>Why the edit was refused, in plain words, or null when it was made.</summary>
    public string? RefusalReason { get; }

    /// <summary>A report for an edit that was refused.</summary>
    /// <param name="reason">Why, in plain words.</param>
    /// <returns>A report with empty lists.</returns>
    internal static ProvinceChanges Refused(string reason)
    {
        AddLineResult nothing = new AddLineResult(new string[0], new string[0], new string[0], new string[0], refused: true);
        return new ProvinceChanges(new string[0], new string[0], new string[0], nothing, new string[0], reason);
    }

    private static List<string> Sorted(IEnumerable<string> ids)
    {
        List<string> list = new List<string>(ids);
        list.Sort(string.CompareOrdinal);
        return list;
    }
}
