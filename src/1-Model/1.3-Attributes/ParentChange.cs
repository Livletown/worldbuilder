// ParentChange.cs
//
// WHAT: one line of a group's history (format 1.10): "from this date on,
// the group lies in this larger group" (or in none, when ParentId is
// null), and, in a family whose groups may overlap, also in these other
// larger groups. Example: from "Year 1204", the area Léon lies in the
// region Normandy instead of Brittany.
//
// WHY: the project owner asked to move a smaller group to another larger
// group "including through dates": borders of who-belongs-to-whom change
// in history, like the owner of a province. It is written the Paradox way,
// like a province's values (ValueChange in subset 1.4): only the changes,
// each "from this date on", until the next one.
//
// Subset 1.3 knows nothing about dates: a change names its date by ID
// only. Subset 1.4 (TimedAttributes) knows the dates' order and works out
// which change holds at a date (AttributeDefinitionDated.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// "From this date on, the group lies in this larger group" (see the file header).
/// Example: <c>new ParentChange("dt-1204", "gr-normandy")</c>.
/// </summary>
public sealed class ParentChange
{
    /// <summary>Creates a change.</summary>
    /// <param name="dateId">The ID of the date it starts at.</param>
    /// <param name="parentId">The main larger group from then on, or null for none.</param>
    /// <param name="otherParentIds">The other larger groups (overlapping families only); null means none.</param>
    /// <param name="extras">Fields from newer app versions, kept unchanged; null means none.</param>
    public ParentChange(string dateId, string? parentId, IEnumerable<string>? otherParentIds = null, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(dateId);
        DateId = dateId;
        ParentId = parentId;
        OtherParentIds = otherParentIds == null ? new List<string>() : new List<string>(otherParentIds);
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The ID of the date the change starts at.</summary>
    public string DateId { get; }

    /// <summary>The main larger group from that date on, or null for none.</summary>
    public string? ParentId { get; }

    /// <summary>The other larger groups from that date on (empty unless the family allows overlaps).</summary>
    public IReadOnlyList<string> OtherParentIds { get; }

    /// <summary>Fields from newer app versions, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>A copy with other larger groups, at the same date.</summary>
    /// <param name="parentId">The new main larger group, or null.</param>
    /// <param name="otherParentIds">The new other larger groups.</param>
    /// <returns>The copy.</returns>
    public ParentChange WithParents(string? parentId, IEnumerable<string> otherParentIds)
    {
        return new ParentChange(DateId, parentId, otherParentIds, Extras);
    }

    /// <summary>True when two changes say exactly the same thing.</summary>
    /// <param name="other">The other change.</param>
    /// <returns>True when every part is the same.</returns>
    public bool SameAs(ParentChange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return DateId == other.DateId && ParentId == other.ParentId && ReferenceEquals(Extras, other.Extras)
            && SameIds(OtherParentIds, other.OtherParentIds);
    }

    /// <summary>True when two lists of IDs hold the same IDs in the same order.</summary>
    /// <param name="first">The first list.</param>
    /// <param name="second">The second list.</param>
    /// <returns>True when they are the same.</returns>
    public static bool SameIds(IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (!string.Equals(first[i], second[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
