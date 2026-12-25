// CharacterFilter.cs (subset 1.9 Characters)
//
// WHAT: which characters a list keeps, by family, by date and by attributes:
//   - the family: everyone, the people of one lineage, or the people without
//     a lineage; for one lineage, WithSpouses also keeps the husbands and
//     wives who have no relatives elsewhere (FamilyMembers.cs);
//   - the date: only the people alive at a number (LifeSpan.cs: from the
//     birth, included, to the death, excluded; someone whose birth or death
//     is unknown counts as alive on that side);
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
/// Example: <c>new CharacterFilter { LineageId = "ln-1", WithSpouses = true }.Matching(book)</c>.
/// </summary>
public sealed record CharacterFilter
{
    /// <summary>Keeps only the people of this lineage, or null for no such limit.</summary>
    public string? LineageId { get; init; }

    /// <summary>True to keep only the people without a lineage (then <see cref="LineageId"/> is not used).</summary>
    public bool NoLineage { get; init; }

    /// <summary>True to also keep the spouses, without relatives elsewhere, of the lineage's people (used only with <see cref="LineageId"/>).</summary>
    public bool WithSpouses { get; init; }

    /// <summary>Keeps only the people alive at this number, or null for no such limit.</summary>
    public double? AliveAt { get; init; }

    /// <summary>The conditions on attributes; all must be met.</summary>
    public IReadOnlyList<AttributeCondition> Conditions { get; init; } = new List<AttributeCondition>();

    /// <summary>The number at which attribute values are read, or null for "at any time".</summary>
    public double? At { get; init; }

    /// <summary>True when the filter keeps everyone.</summary>
    public bool KeepsEveryone
    {
        get { return LineageId == null && !NoLineage && AliveAt == null && Conditions.Count == 0; }
    }

    /// <summary>The people the filter keeps.</summary>
    /// <param name="book">The characters.</param>
    /// <returns>Their IDs (a new set).</returns>
    public HashSet<string> Matching(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> family = new HashSet<string>(StringComparer.Ordinal);
        foreach (Character person in book.Characters)
        {
            bool inFamily = NoLineage ? person.LineageId == null : LineageId == null || person.LineageId == LineageId;
            if (inFamily)
            {
                family.Add(person.Id);
            }
        }

        if (WithSpouses && LineageId != null && !NoLineage)
        {
            family = FamilyMembers.WithOwnSpouses(book, family);
        }

        family.RemoveWhere(id => !IsAliveThen(book.Find(id)!) || !MeetsConditions(book.Find(id)!));
        return family;
    }

    private bool IsAliveThen(Character person)
    {
        return AliveAt == null || LifeSpan.IsAliveAt(person, AliveAt.Value);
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
