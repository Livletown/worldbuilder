// ValueOverSpanCommand.cs
//
// WHAT: the command "set a value over a span of dates" (step 10, the
// design document's "bulk change"): gives several provinces one value from
// a first date until an end date, after which each province goes back to
// what it had. Example: the 40 provinces of a temporary conquest belong to
// the Realm of Ash from Year 1066 until Year 1204. The work itself is done
// by TimedAttributes.WithValueOverSpan (subset 1.4), which explains the
// rules; changes already planned inside the span are replaced.
//
// WHY A TIME COMMAND (ITimeCommand) AND NOT AN ATTRIBUTE COMMAND: attribute
// commands see one date only (the date shown). A span touches two dates and
// what lies between, which only the whole history holds. It is still one
// undo step, through MapEditor.Execute.
//
// WHY NOT FOR GROUP FAMILIES: putting a province in a group follows rules
// that also move other groups (PlaceInGroupCommand.cs). Doing that over a
// span would need those rules at two dates at once; the command refuses
// instead of guessing. Groups can still be changed at one date.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Sets one attribute's value for some provinces from one date until another (see the file header).
/// Example: <c>new ValueOverSpanCommand(owner.Id, selected, AttributeValue.FromChoice(ash.Id), "dt-1066", "dt-1204")</c>.
/// </summary>
public sealed class ValueOverSpanCommand : ITimeCommand
{
    private readonly string attributeId;
    private readonly List<string> provinceIds;
    private readonly AttributeValue? value;
    private readonly string fromDateId;
    private readonly string? untilDateId;

    /// <summary>Prepares the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="value">The value over the span, or null for "no value".</param>
    /// <param name="fromDateId">The first date of the span.</param>
    /// <param name="untilDateId">The date where the span ends (the old values come back there), or null for "to the end".</param>
    /// <exception cref="ArgumentException">When no province is given.</exception>
    public ValueOverSpanCommand(string attributeId, IEnumerable<string> provinceIds, AttributeValue? value,
        string fromDateId, string? untilDateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(fromDateId);
        this.attributeId = attributeId;
        this.provinceIds = new List<string>(provinceIds);
        this.value = value;
        this.fromDateId = fromDateId;
        this.untilDateId = untilDateId;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Set value over dates"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        string? refusal = FindRefusal(history);
        if (refusal != null)
        {
            return TimeEdit.Refused(refusal);
        }

        return TimeEdit.Done(history.WithValueOverSpan(attributeId, provinceIds, value, fromDateId, untilDateId));
    }

    // Every reason to refuse, checked before anything changes; null when none.
    private string? FindRefusal(TimedAttributes history)
    {
        AttributeDefinition? attribute = history.Starting.Find(attributeId);
        if (attribute == null)
        {
            return "This attribute no longer exists.";
        }

        if (attribute.Kind == AttributeKind.Groups)
        {
            return "Group families cannot be set over a span of dates; change them at one date instead.";
        }

        if (attribute.Kind == AttributeKind.FromNewerApp)
        {
            return "This attribute was made by a newer version of the app and cannot be changed here.";
        }

        if (value != null && !value.Fits(attribute))
        {
            return "This value does not fit the attribute '" + attribute.Name + "'.";
        }

        HistoryDate? from = history.Timeline.Find(fromDateId);
        if (from == null)
        {
            return "The first date no longer exists.";
        }

        if (untilDateId == null)
        {
            return null;
        }

        HistoryDate? until = history.Timeline.Find(untilDateId);
        if (until == null)
        {
            return "The end date no longer exists.";
        }

        return until.Order <= from.Order ? "The end date must come after the first date." : null;
    }
}
