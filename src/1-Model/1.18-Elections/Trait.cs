// Trait.cs
//
// WHAT: one characteristic of the people, such as Religion, Generation, Class
// or Region, chosen freely by the user, with its values (Catholic,
// Protestant...). Everybody has exactly one value of each trait.
//   - Starts: how the people are shared out at the start. The key is
//     (given, value): "given" is empty, or a value of the trait named by
//     StartsVaryWith (then Bretons and Normans can start with other religions).
//     The numbers are weights: 30 and 70 mean the same as 3 and 7.
//   - Change: what happens to it as time passes (TraitChange).
//   - Moves: for ByChance, the matrix of the project owner's idea: out of 100
//     people with one value, how many take another at each cycle. The key is
//     (given, from, to); "given" works as above, with MovesVaryWith. What is
//     left out of 100 stays.
//   - Pull: 0 to 100, how much people follow the crowd. At 0 the matrix is
//     used as it is (a plain Markov chain); at 100 the chance of taking a
//     value grows in proportion to how common the value is.
//
// WHY AGE IS NOT A MATRIX (agreed with the project owner): nobody becomes old
// by chance. With Ages, people move to the next value after its Years, those
// of the last value die, and children enter the first one.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>How a trait changes as time passes.</summary>
public enum TraitChange
{
    /// <summary>Nobody ever changes (for example the region). Children take after their parents.</summary>
    Never,

    /// <summary>At each cycle, people may take another value, by the chances of the matrix.</summary>
    ByChance,

    /// <summary>People grow older: from each value to the next, then they die.</summary>
    Ages,
}

/// <summary>One value of a trait, such as "Catholic".</summary>
/// <param name="Id">A unique ID ("tv-...").</param>
/// <param name="Name">Its name.</param>
public sealed record TraitValue(string Id, string Name)
{
    /// <summary>The usual number of years of a value of age.</summary>
    public const double UsualYears = 20;

    /// <summary>For a trait of age only: how many years people stay in it.</summary>
    public double Years { get; init; } = UsualYears;

    /// <summary>Its colour in the pictures.</summary>
    public MapColour Colour { get; init; } = ElectionColours.At(0);

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;
}

/// <summary>One characteristic of the people (see the file header).</summary>
/// <param name="Id">A unique ID ("tr-...").</param>
/// <param name="Name">Its name, such as "Religion".</param>
public sealed record Trait(string Id, string Name)
{
    /// <summary>Its values, in the order shown (for ages: from the youngest to the oldest).</summary>
    public IReadOnlyList<TraitValue> Values { get; init; } = new List<TraitValue>();

    /// <summary>How it changes as time passes.</summary>
    public TraitChange Change { get; init; } = TraitChange.Never;

    /// <summary>The trait on which the starting shares depend (it stands before this one in the list), or null.</summary>
    public string? StartsVaryWith { get; init; }

    /// <summary>The starting shares; key: (given value or "", value).</summary>
    public NumberTable Starts { get; init; } = NumberTable.Empty;

    /// <summary>The trait on which the chances of changing depend, or null.</summary>
    public string? MovesVaryWith { get; init; }

    /// <summary>The chances of changing at each cycle, in percent; key: (given value or "", from, to).</summary>
    public NumberTable Moves { get; init; } = NumberTable.Empty;

    /// <summary>How much people follow the crowd, from 0 to 100.</summary>
    public double Pull { get; init; }

    /// <summary>
    /// The attribute of the provinces it was taken from (subset 1.20), or null. Its values then
    /// have the IDs of the choices (or groups) of that attribute, so the votes can be shown on the map.
    /// </summary>
    public string? AttributeId { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>One of its values, by ID.</summary>
    /// <param name="valueId">The ID.</param>
    /// <returns>The value, or null.</returns>
    public TraitValue? FindValue(string? valueId)
    {
        int index = IndexOf(valueId);
        return index < 0 ? null : Values[index];
    }

    /// <summary>The place of a value in the list.</summary>
    /// <param name="valueId">The value's ID.</param>
    /// <returns>The place from 0 on, or -1.</returns>
    public int IndexOf(string? valueId)
    {
        for (int i = 0; i < Values.Count; i++)
        {
            if (string.Equals(Values[i].Id, valueId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
