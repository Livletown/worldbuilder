// FamilySetMarriages.cs
//
// WHAT: another part of the FamilySetGenerator class ("partial class"): the
// marriages of one generation (step 3 of FamilySetGenerator.cs).
//
// WHO MARRIES WHOM:
//   1. each child marries at the "share who marry"; of those, the share
//      "between families" LOOKS for a spouse in another of the families;
//   2. the people who look are taken from the eldest to the youngest. Each
//      one gets, at random, one of the people of the other sex who also
//      look, are not taken yet, and fit (see below);
//   3. whoever looked and found nobody, and whoever did not look, marries
//      someone new from outside, as in the lineage generator.
//
// WHO FITS: another family; no shared ancestor within the generations
// avoided (Kinship.cs); and one year when both have a marriage age between
// the two numbers of the settings and are both alive.
//
// WHY NOT THE BEST POSSIBLE MATCHING: taking people one after the other can
// leave two people alone who would have fitted with other partners. An
// exact matching exists (bipartite matching, for example Hopcroft and Karp,
// 1973) but real marriages were not planned that well either, and the
// simple way is easier to read. The note says how many found nobody.
//
// WHY ONLY WITHIN ONE GENERATION: the families advance one generation at a
// time, so the next generation is not born yet when this one marries. Cousins
// can therefore marry, but never an uncle and a niece.
//
// WHY ONLY ANOTHER FAMILY: two families marrying is what the user asks for.
// Cousins can still marry when they are allowed to: the children of two
// sisters belong to the families of their two fathers.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see FamilySetGenerator.cs).</summary>
public sealed partial class FamilySetGenerator
{
    private int foundNobody;  // how many grown-ups looked in another family in vain, for the note

    // Marries the children of one generation; returns the new couples, eldest child first.
    private List<Couple> MarryGeneration(List<Character> children)
    {
        List<Character> looking = new List<Character>();
        List<Character> outside = new List<Character>();
        foreach (Character child in children)
        {
            if (!random.Chance(settings.MarryPercent))
            {
                continue;
            }

            if (random.Chance(Math.Clamp(request.BetweenFamiliesPercent, 0, 100)))
            {
                looking.Add(child);
            }
            else
            {
                outside.Add(child);
            }
        }

        List<Couple> couples = new List<Couple>();
        MarryBetweenFamilies(looking, couples, outside);
        foreach (Character child in outside)
        {
            MarryOutside(child, couples);
        }

        return couples;
    }

    // Point 2 of the file header; those who find nobody are added to "outside".
    private void MarryBetweenFamilies(List<Character> looking, List<Couple> couples, List<Character> outside)
    {
        // Eldest first; the place in the list settles equal births, so the order is always the same.
        List<(Character Person, int Place)> order = new List<(Character Person, int Place)>();
        foreach (Character person in looking)
        {
            order.Add((person, order.Count));
        }

        order.Sort((a, b) => a.Person.Birth.Number == b.Person.Birth.Number ? a.Place.CompareTo(b.Place) : BirthOf(a.Person).CompareTo(BirthOf(b.Person)));

        // Everyone's ancestors are listed once: comparing two lists is then quick.
        Dictionary<string, Dictionary<string, int>> ancestors = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        foreach (Character person in looking)
        {
            ancestors[person.Id] = Kinship.AncestorsOf(book, person.Id, settings.Generations + 1);
        }

        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        foreach ((Character person, int _) in order)
        {
            if (taken.Contains(person.Id))
            {
                continue;
            }

            Character? spouse = FindSpouse(person, order, taken, ancestors);
            if (spouse == null)
            {
                outside.Add(person);
                if (DeathOf(person) - BirthOf(person) > settings.MarriageAgeMin)
                {
                    foundNobody++;  // a child who died young was not really looking
                }

                continue;
            }

            taken.Add(person.Id);
            taken.Add(spouse.Id);
            (int earliest, int latest) = WeddingYears(person, spouse);
            double married = Math.Max(BirthOf(person), BirthOf(spouse)) + random.Between(earliest, latest);
            couples.Add(AddMarriage(person, spouse, married, out Marriage marriage));
            between.Add(new MarriageBetweenFamilies(marriage, Kinship.SharedAncestor(ancestors[person.Id], ancestors[spouse.Id])));
        }
    }

    // One of the people who fit, at random, or null.
    private Character? FindSpouse(Character person, List<(Character Person, int Place)> order, HashSet<string> taken,
        Dictionary<string, Dictionary<string, int>> ancestors)
    {
        List<Character> candidates = new List<Character>();
        foreach ((Character other, int _) in order)
        {
            if (other.Sex == person.Sex || other.LineageId == person.LineageId || taken.Contains(other.Id))
            {
                continue;
            }

            (int earliest, int latest) = WeddingYears(person, other);
            if (earliest <= latest)
            {
                candidates.Add(other);
            }
        }

        // Kinship is slower to check than ages, so it is checked only on the person drawn.
        while (candidates.Count > 0)
        {
            int drawn = random.NextBelow(candidates.Count);
            Character candidate = candidates[drawn];
            if (!Kinship.AreRelated(ancestors[person.Id], ancestors[candidate.Id], Math.Max(1, request.AvoidedKinship)))
            {
                return candidate;
            }

            candidates.RemoveAt(drawn);
        }

        return null;
    }

    // The years, counted from the younger one's birth, when two people can
    // marry; the first is above the second when there is none.
    private (int Earliest, int Latest) WeddingYears(Character one, Character other)
    {
        double youngerBirth = Math.Max(BirthOf(one), BirthOf(other));
        double elderBirth = Math.Min(BirthOf(one), BirthOf(other));
        double firstDeath = Math.Min(DeathOf(one), DeathOf(other));
        double last = Math.Min(elderBirth + settings.MarriageAgeMax, firstDeath - 1);  // both live at least a year after the wedding
        return (settings.MarriageAgeMin, (int)Math.Floor(last - youngerBirth));
    }

    // Point 3 of the file header: a new spouse from outside, who belongs to no
    // family but has the same values (culture...), as in the lineage generator.
    private void MarryOutside(Character child, List<Couple> couples)
    {
        double married = BirthOf(child) + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
        if (married >= DeathOf(child))
        {
            return;  // died before the age of marrying
        }

        Sex spouseSex = child.Sex == Sex.Male ? Sex.Female : Sex.Male;
        Character spouse = people.MakeGrownUp(book, spouseSex, married, null, ValuesOf(child.LineageId));
        Add(spouse);
        couples.Add(AddMarriage(child, spouse, married, out _));
    }
}
