// ValueChange.cs
//
// WHAT: one line of a province's history for one attribute: "from this
// date on, the value is V" (or "from this date on, no value", when V is
// null). Example: from "Year 1066", Owner = Realm of Ash.
//
// WHY "FROM THIS DATE ON": this is how Paradox games write history (design
// decision 9a). A value stays until the next change, so the author writes
// only what changes, not the whole map at every date.

using System;
using FantasyMap.Model.Attributes;

namespace FantasyMap.Model.Time;

/// <summary>
/// "From this date on, the value is Value" (see the file header).
/// Example: <c>new ValueChange("dt-1066", AttributeValue.FromChoice("ch-ash"))</c>.
/// </summary>
/// <param name="DateId">The ID of the date from which the value holds.</param>
/// <param name="Value">The value from that date on, or null for "no value".</param>
public sealed record ValueChange(string DateId, AttributeValue? Value)
{
    /// <summary>The ID of the date from which the value holds.</summary>
    public string DateId { get; } = DateId ?? throw new ArgumentNullException(nameof(DateId));
}
