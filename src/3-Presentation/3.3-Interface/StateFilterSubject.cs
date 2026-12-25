// StateFilterSubject.cs (subset 3.3 Interface)
//
// WHAT: what the common filter can ask of STATES: their tags, their
// attributes, and whether they hold provinces at a date. The other kinds
// are in FilterSubjects.cs.
//
// WHY APART: only states need the map as it is at another date.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The states of one States attribute (see the file header).</summary>
public sealed class StateFilterSubject : IFilterSubject
{
    private readonly EditingSession session;
    private readonly string attributeId;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="attributeId">The States attribute.</param>
    public StateFilterSubject(EditingSession session, string attributeId)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(attributeId);
        this.session = session;
        this.attributeId = attributeId;
    }

    /// <inheritdoc />
    public bool HasFamilies => false;

    /// <inheritdoc />
    public string DateLabel => "With provinces";

    /// <inheritdoc />
    public string DateTip => "Keeps the states that hold a province or a city at this date, directly or through a state under them.";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => session.Editor.Characters.StateAttributes;

    /// <inheritdoc />
    public IEnumerable<string> Tags
    {
        get
        {
            foreach (PoliticalState state in States(session.Editor.Attributes))
            {
                foreach (string tag in state.Tags)
                {
                    yield return tag;
                }
            }
        }
    }

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public HashSet<string> Kept(FilterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        HashSet<string>? holders = choices.Date == null ? null : HoldersAt(choices.Date.Value);
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (PoliticalState state in States(session.Editor.Attributes))
        {
            if ((holders == null || holders.Contains(state.Id)) && MeetsConditions(state.Id, choices))
            {
                kept.Add(state.Id);
            }
        }

        return kept;
    }

    private IReadOnlyList<PoliticalState> States(AttributeBook book)
    {
        return book.Find(attributeId)?.States ?? Array.Empty<PoliticalState>();
    }

    private bool MeetsConditions(string stateId, FilterChoices choices)
    {
        CharacterBook book = session.Editor.Characters;
        foreach (AttributeCondition condition in choices.Conditions)
        {
            List<AttributeValue> values = new List<AttributeValue>();
            if (choices.ValuesAt == null)
            {
                foreach (StateValue entry in book.StateValuesOf(stateId, condition.AttributeId))
                {
                    values.Add(entry.Value);
                }
            }
            else if (book.StateValueAt(stateId, condition.AttributeId, choices.ValuesAt.Value) is AttributeValue inForce)
            {
                values.Add(inForce);
            }

            if (!condition.IsMetBy(values))
            {
                return false;
            }
        }

        return true;
    }

    // The states holding something at a number: the map is as at the last
    // of its dates that is not after the number, or as at the start.
    private HashSet<string> HoldersAt(double number)
    {
        string? dateId = null;
        foreach (HistoryDate date in session.Editor.Timed.Timeline.Dates)
        {
            dateId = date.Order <= number ? date.Id : dateId;  // the dates are sorted
        }

        AttributeBook then = session.Editor.Timed.StateAt(dateId);
        HashSet<string> holders = new HashSet<string>(StringComparer.Ordinal);
        AttributeDefinition? attribute = then.Find(attributeId);
        if (attribute == null)
        {
            return holders;
        }

        foreach (AttributeValue value in then.ValuesOf(attributeId).Values)
        {
            foreach (PoliticalState holder in attribute.UpperChain(value.ChoiceId ?? ""))
            {
                holders.Add(holder.Id);
            }
        }

        return holders;
    }
}
