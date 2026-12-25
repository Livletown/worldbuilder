// FilterSubjects.cs (subset 3.3 Interface)
//
// WHAT: what the common filter (ObjectFilterPanel.cs) can ask of each kind
// of object, and which objects then stay:
//   kind         tag   attributes        date
//   characters   yes   theirs            alive at the date; also the family
//   lineages     yes   (they have none)  founded by the date
//   states       yes   theirs            with provinces at the date
//   groups, attributes: the tag only (nothing about them has a date)
//
// WHY ONE INTERFACE: the panel then looks and works the same in every list.
//
// UNKNOWN DATES: a lineage whose founding is not known stays in the list,
// as someone without a birth date counts as born (LifeSpan.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the user chose in the filter, besides the tag (the panel looks at that one itself).</summary>
public sealed record FilterChoices
{
    /// <summary>Keeps only the people of this lineage, or null.</summary>
    public string? LineageId { get; init; }

    /// <summary>True to keep only the people without a lineage.</summary>
    public bool NoLineage { get; init; }

    /// <summary>True to also keep the spouses of the lineage's people.</summary>
    public bool WithSpouses { get; init; }

    /// <summary>The number asked for in the date line, or null for no limit.</summary>
    public double? Date { get; init; }

    /// <summary>The conditions on attributes; all must be met.</summary>
    public IReadOnlyList<AttributeCondition> Conditions { get; init; } = new List<AttributeCondition>();

    /// <summary>The number at which attribute values are read, or null for any value ever held.</summary>
    public double? ValuesAt { get; init; }

    /// <summary>True when nothing is asked.</summary>
    public bool KeepsAll
    {
        get { return LineageId == null && !NoLineage && Date == null && Conditions.Count == 0; }
    }
}

/// <summary>One kind of object for the filter (see the file header).</summary>
public interface IFilterSubject
{
    /// <summary>True when the "Family" list makes sense.</summary>
    bool HasFamilies { get; }

    /// <summary>The words before the date's list, for example "Alive"; "" for no date line.</summary>
    string DateLabel { get; }

    /// <summary>The explanation of the date line.</summary>
    string DateTip { get; }

    /// <summary>The attributes a condition can be about, hidden ones included; null when this kind has none.</summary>
    IReadOnlyList<AttributeDefinition>? Attributes { get; }

    /// <summary>The tags in use, as they come.</summary>
    IEnumerable<string> Tags { get; }

    /// <summary>Words added to the count when a date is chosen, for example "ages at "; "" for none.</summary>
    string CountNote { get; }

    /// <summary>The objects that stay.</summary>
    /// <param name="choices">What the user chose.</param>
    /// <returns>Their IDs.</returns>
    HashSet<string> Kept(FilterChoices choices);
}

/// <summary>The characters (see the file header).</summary>
public sealed class CharacterFilterSubject : IFilterSubject
{
    private readonly EditingSession session;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    public CharacterFilterSubject(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
    }

    /// <inheritdoc />
    public bool HasFamilies => true;

    /// <inheritdoc />
    public string DateLabel => "Alive";

    /// <inheritdoc />
    public string DateTip => "Keeps the people alive at this date: born by then, and not dead yet. Someone without a birth or a death number counts as alive on that side.";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => session.Editor.Characters.CharacterAttributes;

    /// <inheritdoc />
    public IEnumerable<string> Tags
    {
        get
        {
            foreach (Character person in session.Editor.Characters.Characters)
            {
                foreach (string tag in person.Tags)
                {
                    yield return tag;
                }
            }
        }
    }

    /// <inheritdoc />
    public string CountNote => "ages at ";  // the rows tell the age at the filter's date

    /// <inheritdoc />
    public HashSet<string> Kept(FilterChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        CharacterFilter filter = new CharacterFilter
        {
            LineageId = choices.LineageId,
            NoLineage = choices.NoLineage,
            WithSpouses = choices.WithSpouses,
            AliveAt = choices.Date,
            Conditions = choices.Conditions,
            At = choices.ValuesAt,
        };
        return filter.Matching(session.Editor.Characters);
    }
}

/// <summary>The lineages (see the file header).</summary>
public sealed class LineageFilterSubject : IFilterSubject
{
    private readonly EditingSession session;

    /// <summary>Creates the subject.</summary>
    /// <param name="session">The open map's editing session.</param>
    public LineageFilterSubject(EditingSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        this.session = session;
    }

    /// <inheritdoc />
    public bool HasFamilies => false;

    /// <inheritdoc />
    public string DateLabel => "Founded by";

    /// <inheritdoc />
    public string DateTip => "Keeps the lineages founded at this date or before. One without a founding number is always kept.";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => null;

    /// <inheritdoc />
    public IEnumerable<string> Tags
    {
        get
        {
            foreach (Lineage lineage in session.Editor.Characters.Lineages)
            {
                foreach (string tag in lineage.Tags)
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
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (Lineage lineage in session.Editor.Characters.Lineages)
        {
            if (choices.Date == null || lineage.Founded.Number == null || lineage.Founded.Number <= choices.Date)
            {
                kept.Add(lineage.Id);
            }
        }

        return kept;
    }
}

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

/// <summary>A kind of object that only has tags: groups and attributes (see the file header).</summary>
public sealed class TagFilterSubject : IFilterSubject
{
    private readonly Func<IEnumerable<string>> tags;

    /// <summary>Creates the subject.</summary>
    /// <param name="tags">Returns the tags in use now.</param>
    public TagFilterSubject(Func<IEnumerable<string>> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        this.tags = tags;
    }

    /// <inheritdoc />
    public bool HasFamilies => false;

    /// <inheritdoc />
    public string DateLabel => "";

    /// <inheritdoc />
    public string DateTip => "";

    /// <inheritdoc />
    public IReadOnlyList<AttributeDefinition>? Attributes => null;

    /// <inheritdoc />
    public IEnumerable<string> Tags => tags();

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public HashSet<string> Kept(FilterChoices choices)
    {
        return new HashSet<string>(StringComparer.Ordinal);  // never asked: this kind has nothing but tags
    }
}
