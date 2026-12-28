// MemberTraits.cs
//
// WHAT: what an elected person is, from the values the simulation drew for them
// (ElectedGroup, 1.19): a noble, a Catholic, of the north, between 30 and 45.
//   - Their age gives their year of birth.
//   - A trait with the values "Men" and "Women" gives their sex.
//   - Every other trait becomes an attribute of characters, with the same values and
//     colours, made when missing: a parliament can then be coloured by it.
//
// THE ATTRIBUTES BELONG TO THE COUNTRY: their IDs begin with its ID, so that a later
// use finds them, and takes back what an earlier one gave.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>From the kinds of the simulation to people (see the file header).</summary>
public sealed class MemberTraits
{
    private static readonly string[] MenWords = { "men", "man", "male", "males" };
    private static readonly string[] WomenWords = { "women", "woman", "female", "females" };

    private const double UsualLife = 100;

    private readonly Society society;
    private readonly Trait? ages;

    /// <summary>Prepares for a country.</summary>
    /// <param name="society">The country.</param>
    public MemberTraits(Society society)
    {
        this.society = society;
        ages = SittingRule.AgesOf(society);
    }

    /// <summary>True when a trait of the country says who is a man and who is a woman.</summary>
    public bool SayTheSex
    {
        get { return new List<Trait>(society.Traits).Exists(IsOfSexes); }
    }

    /// <summary>The longest life of these people, in years. Ages that add up to 60 to 120 years are those of ordinary people: 100.</summary>
    public double LongestLife
    {
        get
        {
            double all = 0;
            foreach (TraitValue value in ages?.Values ?? Array.Empty<TraitValue>())
            {
                all += value.Years;
            }

            return all <= 0 || (all >= 60 && all <= 120) ? UsualLife : all;
        }
    }

    /// <summary>The place of a trait in the country.</summary>
    /// <param name="traitId">The trait.</param>
    /// <returns>Its place, or -1.</returns>
    public int PlaceOf(string traitId)
    {
        return new List<Trait>(society.Traits).FindIndex(trait => trait.Id == traitId);
    }

    /// <summary>Whether a person is in the last value of the ages.</summary>
    /// <param name="values">The place of their value for each trait.</param>
    /// <returns>False without ages.</returns>
    public bool AreTheOldest(IReadOnlyList<int> values)
    {
        return ages != null && values[PlaceOf(ages.Id)] == ages.Values.Count - 1;
    }

    /// <summary>The attribute that holds a trait. Example: "at-sy-3f9k-tr-7x".</summary>
    /// <param name="society">The country.</param>
    /// <param name="traitId">The trait.</param>
    /// <returns>Its ID.</returns>
    public static string AttributeId(Society society, string traitId)
    {
        return PutResultsCommand.IdStart("at", society) + traitId;
    }

    /// <summary>The traits that become attributes: all but the ages and the sexes.</summary>
    /// <returns>The traits.</returns>
    public List<Trait> ForAttributes()
    {
        return new List<Trait>(society.Traits).FindAll(trait => trait.Change != TraitChange.Ages && trait.Values.Count > 0 && !IsOfSexes(trait));
    }

    /// <summary>The sex of a person, when a trait says it.</summary>
    /// <param name="values">The place of their value for each trait.</param>
    /// <returns>The sex; null when no trait says it.</returns>
    public Sex? SexOf(IReadOnlyList<int> values)
    {
        for (int t = 0; t < society.Traits.Count; t++)
        {
            if (IsOfSexes(society.Traits[t]))
            {
                return Is(WomenWords, society.Traits[t].Values[values[t]].Name) ? Sex.Female : Sex.Male;
            }
        }

        return null;
    }

    /// <summary>The ages a person can have.</summary>
    /// <param name="values">The place of their value for each trait.</param>
    /// <param name="youngest">The youngest, when no trait says it.</param>
    /// <param name="oldest">The oldest, when no trait says it.</param>
    /// <returns>The first and the last age.</returns>
    public (int From, int Until) AgesFor(IReadOnlyList<int> values, int youngest, int oldest)
    {
        if (ages == null)
        {
            return (youngest, oldest);
        }

        int place = PlaceOf(ages.Id);
        (double from, double until) = SittingRule.YearsOf(ages, ages.Values[values[place]].Id);
        double grown = until > SittingRule.GrownAge ? Math.Max(from, SittingRule.GrownAge) : from;
        int first = (int)Math.Ceiling(grown);
        return (first, Math.Max(first, (int)Math.Ceiling(until) - 1));
    }

    /// <summary>Whether a person can still be elected under a law.</summary>
    /// <param name="law">The law.</param>
    /// <param name="values">The place of their value for each trait when they were elected.</param>
    /// <param name="age">Their age now.</param>
    /// <returns>True when they can.</returns>
    public bool CanSit(ElectionLaw law, IReadOnlyList<int> values, double age)
    {
        return SittingRule.Fits(society, law, traitId =>
        {
            int place = PlaceOf(traitId);
            if (place < 0 || society.Traits[place].Values.Count == 0)
            {
                return null;
            }

            Trait trait = society.Traits[place];
            return trait == ages ? ValueAt(ages, age) : trait.Values[values[place]].Id;
        });
    }

    /// <summary>The values of a person's attributes.</summary>
    /// <param name="values">The place of their value for each trait.</param>
    /// <returns>One value for each trait that is an attribute.</returns>
    public List<CharacterValue> ValuesFor(IReadOnlyList<int> values)
    {
        List<CharacterValue> given = new List<CharacterValue>();
        foreach (Trait trait in ForAttributes())
        {
            int place = PlaceOf(trait.Id);
            given.Add(new CharacterValue(AttributeId(society, trait.Id), null, AttributeValue.FromChoice(trait.Values[values[place]].Id)));
        }

        return given;
    }

    private static string ValueAt(Trait ages, double age)
    {
        foreach (TraitValue value in ages.Values)
        {
            if (age < SittingRule.YearsOf(ages, value.Id).Until)
            {
                return value.Id;
            }
        }

        return ages.Values[^1].Id;
    }

    private static bool IsOfSexes(Trait trait)
    {
        return trait.Values.Count > 0 && new List<TraitValue>(trait.Values).TrueForAll(value => Is(MenWords, value.Name) || Is(WomenWords, value.Name));
    }

    private static bool Is(string[] words, string name)
    {
        return Array.Exists(words, word => string.Equals(word, name, StringComparison.OrdinalIgnoreCase));
    }
}
