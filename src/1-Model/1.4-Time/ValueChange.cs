// ValueChange.cs
//
// WHAT: one line of a province's history for one attribute: "from this
// date on, the value is V" (or "from this date on, no value", when V is
// null). Example: from "Year 1066", Owner = Realm of Ash.
//
// WHY "FROM THIS DATE ON": this is how Paradox games write history (design
// decision 9a). A value stays until the next change, so the author writes
// only what changes, not the whole map at every date.
//
// Extras: fields a newer app version wrote in this change (for example a
// note), kept unchanged so a friend's newer file loses nothing here.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Time;

/// <summary>
/// "From this date on, the value is Value" (see the file header).
/// Example: <c>new ValueChange("dt-1066", AttributeValue.FromChoice("ch-ash"))</c>.
/// </summary>
public sealed record ValueChange
{
    /// <summary>Creates a change.</summary>
    /// <param name="dateId">The ID of the date from which the value holds.</param>
    /// <param name="value">The value from that date on, or null for "no value".</param>
    /// <param name="extras">Fields written by a newer app version, kept unchanged (null means none).</param>
    public ValueChange(string dateId, AttributeValue? value, ExtraFields? extras = null)
    {
        DateId = dateId ?? throw new ArgumentNullException(nameof(dateId));
        Value = value;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The ID of the date from which the value holds.</summary>
    public string DateId { get; }

    /// <summary>The value from that date on, or null for "no value".</summary>
    public AttributeValue? Value { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}
