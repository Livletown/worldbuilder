// CharacterFilter.cs (subset 1.9 Characters)
//
// WHAT: which characters a list keeps, by family, by date, by age and by attributes:
//   - the family: everyone, or the people of any of the chosen lineages
//     (NoLineage adds the people without one); WithSpouses also keeps the
//     husbands and wives, of the chosen lineages' people, who have no
//     relatives elsewhere (FamilyMembers.cs);
//   - the date: only the people alive at a number (LifeSpan.cs: from the
//     birth, included, to the death, excluded; someone whose birth or death
//     is unknown counts as alive on that side);
//   - the age: between two ages, both included, at the number AgesAt. The
//     age is counted in whole years, as the lists show it: someone aged
//     34.5 is 34. Only the living whose birth is known have an age, so the
//     dead, the unborn and people without a birth number are left out;
//   - married or not, with children or not, with an office or not
//     (FamilyStatus.cs), at the number AliveAt, or at any time without one;
//   - the attributes: any number of conditions (AttributeCondition), such as
//     "Religion is Catholic"; a person must meet ALL of them.
//
// WHICH VALUES COUNT: attribute values are dated ("Catholic from 1080"). By
// default (At = null) a condition is met when ANY of the person's values
// fits, whenever it began. With At set, only the value in force at that
// number counts. WHY ANY IS THE DEFAULT: a person born after the date shown
// has no value in force yet; a filter that hides them would surprise
// someone who is looking for "every Catholic of this map".
//
// WHY HERE AND NOT IN THE WINDOW: plain rules, tested without a window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// What a list of characters keeps (see the file header).
/// Example: <c>new CharacterFilter { LineageIds = new[] { "ln-1", "ln-2" }, WithSpouses = true }.Matching(book)</c>.
/// </summary>
public sealed record CharacterFilter
{
    /// <summary>Keeps the people of any of these lineages. Empty, with <see cref="NoLineage"/> false: no such limit.</summary>
    public IReadOnlyList<string> LineageIds { get; init; } = new List<string>();

    /// <summary>True to keep the people without a lineage, besides those of <see cref="LineageIds"/>.</summary>
    public bool NoLineage { get; init; }

    /// <summary>True to also keep the spouses, without relatives elsewhere, of the people of <see cref="LineageIds"/>.</summary>
    public bool WithSpouses { get; init; }

    /// <summary>Keeps only the people alive at this number, or null for no such limit.</summary>
    public double? AliveAt { get; init; }

    /// <summary>The lowest age wanted (included), or null for no limit.</summary>
    public double? YoungestAge { get; init; }

    /// <summary>The highest age wanted (included), or null for no limit.</summary>
    public double? OldestAge { get; init; }

    /// <summary>The number at which ages are counted; null: ages cannot be told, and the two limits are not used.</summary>
    public double? AgesAt { get; init; }

    /// <summary>True for married people, false for the others, null for both.</summary>
    public bool? Married { get; init; }

    /// <summary>True for people with children, false for those without, null for both.</summary>
    public bool? WithChildren { get; init; }

    /// <summary>True for people with an office, false for those without, null for both.</summary>
    public bool? WithOffice { get; init; }

    /// <summary>The conditions on attributes; all must be met.</summary>
    public IReadOnlyList<AttributeCondition> Conditions { get; init; } = new List<AttributeCondition>();

    /// <summary>The number at which attribute values are read, or null for "at any time".</summary>
    public double? At { get; init; }

    /// <summary>True when the filter keeps everyone.</summary>
    public bool KeepsEveryone
    {
        get
        {
            return LineageIds.Count == 0 && !NoLineage && AliveAt == null && !LimitsAge && Conditions.Count == 0
                && Married == null && WithChildren == null && WithOffice == null;
        }
    }

    // The same rule as FilterChoices.LimitsAge (subset 3.3): change both together.
    private bool LimitsAge
    {
        get { return AgesAt != null && (YoungestAge != null || OldestAge != null); }
    }

    /// <summary>The people the filter keeps.</summary>
    /// <param name="book">The characters.</param>
    /// <returns>Their IDs (a new set).</returns>
    public HashSet<string> Matching(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> kept = OfTheFamilies(book);
        HashSet<string> holders = WithOffice == null ? new HashSet<string>() : FamilyStatus.OfficeHolders(book, AliveAt);
        kept.RemoveWhere(id =>
        {
            Character person = book.Find(id)!;
            return !IsAliveThen(person) || !IsOfAge(person) || !MeetsConditions(person)
                || (Married != null && Married != FamilyStatus.IsMarried(book, person, AliveAt))
                || (WithChildren != null && WithChildren != FamilyStatus.HasChildren(book, person, AliveAt))
                || (WithOffice != null && WithOffice != holders.Contains(id));
        });
        return kept;
    }

    // The people of the chosen lineages, with their spouses if asked, and those without a lineage if asked.
    private HashSet<string> OfTheFamilies(CharacterBook book)
    {
        HashSet<string> wanted = new HashSet<string>(LineageIds, StringComparer.Ordinal);
        bool everyone = wanted.Count == 0 && !NoLineage;
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character person in book.Characters)
        {
            if (everyone || (person.LineageId != null && wanted.Contains(person.LineageId)))
            {
                kept.Add(person.Id);
            }
        }

        if (WithSpouses && !everyone)
        {
            // Before the people without a lineage are added: THEIR spouses were not asked for.
            kept = FamilyMembers.WithOwnSpouses(book, kept);
        }

        foreach (Character person in book.Characters)
        {
            if (NoLineage && person.LineageId == null)
            {
                kept.Add(person.Id);
            }
        }

        return kept;
    }

    private bool IsAliveThen(Character person)
    {
        return AliveAt == null || LifeSpan.IsAliveAt(person, AliveAt.Value);
    }

    private bool IsOfAge(Character person)
    {
        if (!LimitsAge)
        {
            return true;
        }

        double? age = LifeSpan.IsAliveAt(person, AgesAt!.Value) ? LifeSpan.AgeAt(person, AgesAt.Value) : null;
        if (age == null)
        {
            return false;
        }

        double wholeYears = Math.Floor(age.Value);
        return (YoungestAge == null || wholeYears >= YoungestAge.Value) && (OldestAge == null || wholeYears <= OldestAge.Value);
    }

    private bool MeetsConditions(Character person)
    {
        foreach (AttributeCondition condition in Conditions)
        {
            if (!condition.IsMetBy(person, At))
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>
/// One condition on a character attribute. With nothing but the attribute,
/// it asks for "any value". Example: <c>new AttributeCondition("at-religion") { Is = AttributeValue.FromChoice("cc-catholic") }</c>.
/// </summary>
/// <param name="AttributeId">The character attribute's ID.</param>
public sealed record AttributeCondition(string AttributeId)
{
    /// <summary>True to ask for people WITHOUT a value (the other limits are then not used).</summary>
    public bool NoValue { get; init; }

    /// <summary>The exact value wanted (a choice, yes or no), or null.</summary>
    public AttributeValue? Is { get; init; }

    /// <summary>For a number attribute: the lowest number wanted (included), or null for no limit.</summary>
    public double? Lowest { get; init; }

    /// <summary>For a number attribute: the highest number wanted (included), or null for no limit.</summary>
    public double? Highest { get; init; }

    /// <summary>For a text attribute: a part the text must contain (capitals ignored), "" for any text.</summary>
    public string TextPart { get; init; } = "";

    /// <summary>Tells whether a person meets the condition.</summary>
    /// <param name="person">The person.</param>
    /// <param name="at">The number at which the value is read, or null to accept any of their values, whenever it began.</param>
    /// <returns>True when they meet it.</returns>
    public bool IsMetBy(Character person, double? at)
    {
        ArgumentNullException.ThrowIfNull(person);
        List<AttributeValue> values = new List<AttributeValue>();
        if (at == null)
        {
            foreach (CharacterValue entry in person.ValuesOf(AttributeId))
            {
                values.Add(entry.Value);
            }
        }
        else if (person.ValueAt(AttributeId, at.Value) is AttributeValue inForce)
        {
            values.Add(inForce);
        }

        return IsMetBy(values);
    }

    /// <summary>Tells whether an object holding these values (of the condition's attribute) meets the condition.</summary>
    /// <param name="values">The values looked at: all of them, or the one in force at a date.</param>
    /// <returns>True when it does.</returns>
    public bool IsMetBy(List<AttributeValue> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return NoValue ? values.Count == 0 : values.Exists(Fits);
    }

    private bool Fits(AttributeValue value)
    {
        if (Is != null && !Is.Equals(value))
        {
            return false;
        }

        if ((Lowest != null && value.Number < Lowest.Value) || (Highest != null && value.Number > Highest.Value))
        {
            return false;
        }

        return TextPart.Length == 0 || (value.Text ?? "").Contains(TextPart, StringComparison.CurrentCultureIgnoreCase);
    }
}
