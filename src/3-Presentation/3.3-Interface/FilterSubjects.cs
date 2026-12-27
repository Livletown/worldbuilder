// FilterSubjects.cs (subset 3.3 Interface)
//
// WHAT: what the common filter (ObjectFilterPanel.cs) can ask of each kind
// of object, and which objects then stay (states: StateFilterSubject.cs):
//   kind         tag   attributes        date
//   characters   yes   theirs            alive at the date; also the dynasties, the age and the family
//   lineages     yes   (they have none)  founded by the date
//   states       yes   theirs            with provinces at the date
//   groups, attributes: the tag only (nothing about them has a date)
//   functions    no    (they have none)  held at the date (FunctionList.cs)
//   leagues      no    (they have none)  with members at the date (LeagueList.cs)
// Dates and name lists have filters of their own (SmallFilters.cs).
//
// WHY ONE INTERFACE: the panel then looks and works the same in every list.
//
// UNKNOWN DATES: a lineage whose founding is not known stays in the list,
// as someone without a birth date counts as born (LifeSpan.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the user chose in the filter, besides the tag (the panel looks at that one itself).</summary>
public sealed record FilterChoices
{
    /// <summary>Keeps the people of any of these lineages; empty for no limit.</summary>
    public IReadOnlyList<string> LineageIds { get; init; } = new List<string>();

    /// <summary>True to keep the people without a lineage (besides those of the lineages chosen).</summary>
    public bool NoLineage { get; init; }

    /// <summary>True to also keep the spouses of the lineages' people.</summary>
    public bool WithSpouses { get; init; }

    /// <summary>The number asked for in the date line, or null for no limit.</summary>
    public double? Date { get; init; }

    /// <summary>The lowest age wanted (included), or null.</summary>
    public double? YoungestAge { get; init; }

    /// <summary>The highest age wanted (included), or null.</summary>
    public double? OldestAge { get; init; }

    /// <summary>The number at which ages are counted, or null when no date is known: the two ages are then no limit.</summary>
    public double? AgesAt { get; init; }

    /// <summary>True for married people, false for the others, null for both.</summary>
    public bool? Married { get; init; }

    /// <summary>True for people with children, false for those without, null for both.</summary>
    public bool? WithChildren { get; init; }

    /// <summary>True for people with an office, false for those without, null for both.</summary>
    public bool? WithOffice { get; init; }

    /// <summary>The conditions on attributes; all must be met.</summary>
    public IReadOnlyList<AttributeCondition> Conditions { get; init; } = new List<AttributeCondition>();

    /// <summary>The number at which attribute values are read, or null for any value ever held.</summary>
    public double? ValuesAt { get; init; }

    /// <summary>True when an age is asked for, and ages can be told: the same rule as in CharacterFilter (subset 1.9), change both together.</summary>
    public bool LimitsAge
    {
        get { return AgesAt != null && (YoungestAge != null || OldestAge != null); }
    }

    /// <summary>True when nothing is asked.</summary>
    public bool KeepsAll
    {
        get
        {
            return LineageIds.Count == 0 && !NoLineage && Date == null && !LimitsAge && Conditions.Count == 0
                && Married == null && WithChildren == null && WithOffice == null;
        }
    }
}

/// <summary>One kind of object for the filter (see the file header).</summary>
public interface IFilterSubject
{
    /// <summary>True for people: they can be asked for by dynasty and by age.</summary>
    bool ArePeople { get; }

    /// <summary>The words before the date's list, for example "Alive"; "" for no date line.</summary>
    string DateLabel { get; }

    /// <summary>The explanation of the date line.</summary>
    string DateTip { get; }

    /// <summary>The attributes a condition can be about, hidden ones included; null when this kind has none.</summary>
    IReadOnlyList<AttributeDefinition>? Attributes { get; }

    /// <summary>The tags in use, as they come.</summary>
    IEnumerable<string> Tags { get; }

    /// <summary>Words added to the count when a date or an age is chosen, for example "ages at "; "" for none.</summary>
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
    public bool ArePeople => true;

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
            LineageIds = choices.LineageIds,
            NoLineage = choices.NoLineage,
            WithSpouses = choices.WithSpouses,
            AliveAt = choices.Date,
            YoungestAge = choices.YoungestAge,
            OldestAge = choices.OldestAge,
            AgesAt = choices.AgesAt,
            Married = choices.Married,
            WithChildren = choices.WithChildren,
            WithOffice = choices.WithOffice,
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
    public bool ArePeople => false;

    /// <inheritdoc />
    public string DateLabel => "Founded by";

    /// <inheritdoc />
    public string DateTip => "Keeps the dynasties founded at this date or before. One without a founding number is always kept.";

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
    public bool ArePeople => false;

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
