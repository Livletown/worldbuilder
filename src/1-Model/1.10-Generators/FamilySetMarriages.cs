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
//      from outside, as in the lineage generator: a member of the families
//      of the map that the user ticked (MapSpouses.cs), or someone new.
//
// WHO FITS: another family; no shared ancestor within the generations
// avoided (Kinship.cs), and never an uncle or a forebear; and one year when
// both have a marriage age between the two numbers of the settings and are
// both alive.
//
// WHY NOT THE BEST POSSIBLE MATCHING: taking people one after the other can
// leave two people alone who would have fitted with other partners. An
// exact matching exists (bipartite matching, for example Hopcroft and Karp,
// 1973) but real marriages were not planned that well either, and the
// simple way is easier to read. The note says how many found nobody.
//
// WHY ONLY WITHIN ONE GENERATION: the families advance one generation at a
// time, so the next generation is not born yet when this one marries. Cousins
// can therefore marry, but never an uncle and a niece. (With ancestors
// chosen in the map it is different: FamilySetTimeline.cs.)
//
// WHY ONLY ANOTHER FAMILY: two families marrying is what the user asks for.
// Cousins can still marry when they are allowed to: the children of two
// sisters belong to the families of their two fathers.
//
// "MIX THE ANCESTORS" (FamilySetAncestors.cs): of those who fit, the ones who
// bring the most other founding couples are tried first; two branches of one
// family may then marry too, when they descend from different ancestors.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see FamilySetGenerator.cs).</summary>
public sealed partial class FamilySetGenerator
{
    private readonly Dictionary<string, Dictionary<string, int>> ancestorsKnown = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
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
            Couple? couple = MarryOutside(child);
            if (couple != null)
            {
                couples.Add(couple);
            }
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

        List<Character> waiting = new List<Character>();
        foreach ((Character person, int _) in order)
        {
            waiting.Add(person);
        }

        foreach ((Character person, int _) in order)
        {
            if (!waiting.Contains(person))
            {
                continue;  // already chosen by someone older
            }

            Character? spouse = FindSpouse(person, waiting);
            if (spouse == null)
            {
                outside.Add(person);
                CountFoundNobody(person);
                continue;
            }

            // Those who found nobody stay in the list: they fit nobody younger
            // either, but taking them out would change the families of older seeds.
            waiting.Remove(person);
            waiting.Remove(spouse);
            couples.Add(MarryBetween(person, spouse));
        }
    }

    private void CountFoundNobody(Character person)
    {
        if (DeathOf(person) - BirthOf(person) > settings.MarriageAgeMin)
        {
            foundNobody++;  // a child who died young was not really looking
        }
    }

    // The wedding of two members of different families.
    private Couple MarryBetween(Character person, Character spouse)
    {
        (int earliest, int latest) = YearsFor(person, spouse);
        double married = Math.Max(BirthOf(person), BirthOf(spouse)) + random.Between(earliest, latest);
        Couple couple = AddMarriage(person, spouse, married, out Marriage marriage);
        between.Add(new MarriageBetweenFamilies(marriage, Kinship.SharedAncestor(AncestorsOf(person), AncestorsOf(spouse))));
        return couple;
    }

    // Everyone's ancestors are listed once: comparing two lists is then quick.
    private Dictionary<string, int> AncestorsOf(Character person)
    {
        if (!ancestorsKnown.TryGetValue(person.Id, out Dictionary<string, int>? found))
        {
            found = Kinship.AncestorsOf(book, person, int.MaxValue);
            ancestorsKnown[person.Id] = found;
        }

        return found;
    }

    // One of the others who fit, at random, or null.
    private Character? FindSpouse(Character person, List<Character> others)
    {
        List<Character> candidates = new List<Character>();
        foreach (Character other in others)
        {
            if (other.Sex == person.Sex || !MayBringTogether(person, other))
            {
                continue;
            }

            (int earliest, int latest) = YearsFor(person, other);
            if (earliest <= latest)
            {
                candidates.Add(other);
            }
        }

        // Kinship is slower to check than ages, so it is checked only on the person drawn.
        foreach (List<Character> group in InOrderOfMixing(person, candidates))
        {
            while (group.Count > 0)
            {
                int drawn = random.NextBelow(group.Count);
                Character candidate = group[drawn];
                if (!Kinship.AreRelated(AncestorsOf(person), AncestorsOf(candidate), Math.Max(1, request.AvoidedKinship))
                    && !Kinship.AreCloseKin(AncestorsOf(person), AncestorsOf(candidate)))
                {
                    return candidate;
                }

                group.RemoveAt(drawn);
            }
        }

        return null;
    }

    // Members of two families, or, when the ancestors are mixed, two members
    // of the same family of whom one descends from an ancestor the other has not.
    private bool MayBringTogether(Character person, Character other)
    {
        return familyOf[other.Id] != familyOf[person.Id]
            || (request.MixAncestors && FounderBitsOf(person) != FounderBitsOf(other));
    }

    // The years, counted from the younger one's birth, when two people can
    // marry; the first is above the second when there is none.
    private (int Earliest, int Latest) YearsFor(Character one, Character other)
    {
        return WeddingYears.Between(settings, BirthOf(one), DeathOf(one), BirthOf(other), DeathOf(other));
    }

    // Point 3 of the file header; null for someone who dies before marrying.
    private Couple? MarryOutside(Character child)
    {
        (Character Spouse, double Married)? match = mapSpouses.Find(book, child, BirthOf(child), DeathOf(child));
        if (match != null)
        {
            return JoinFromMap(child, match.Value.Spouse, match.Value.Married);
        }

        double married = BirthOf(child) + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
        return married < DeathOf(child) ? MarryNewPerson(child, married) : null;
    }

    // A new spouse, maybe from another dynasty, whose values (culture...) are then theirs.
    private Couple MarryNewPerson(Character member, double married)
    {
        Sex spouseSex = member.Sex == Sex.Female ? Sex.Male : Sex.Female;
        IReadOnlyList<CharacterValue> values = mapSpouses.ValuesOf(member.LineageId) ?? valuesOfFamily[familyOf[member.Id]];
        Character spouse = NewSpouse(member, spouseSex, married, values);
        Add(spouse);
        return AddMarriage(member, spouse, married, out _);
    }

    // Someone new, whose dynasty is made too when it is a new one.
    private Character NewSpouse(Character member, Sex spouseSex, double married, IReadOnlyList<CharacterValue> values)
    {
        bool isAncestor = families.Exists(family => family.FounderId == member.Id);
        SpouseOrigin origin = spouseDynasties.MayGiveOne(book, member, isAncestor) && spouseDynasties.IsWanted(random)
            ? spouseDynasties.Choose(book, member, married, random, OwnDynasties())
            : SpouseOrigin.Nowhere;
        if (origin.Made != null)
        {
            spouseLineages.Add(origin.Made);
            book = book.WithLineage(origin.Made);
        }

        if (origin.Note.Length > 0)
        {
            people.AddNote(origin.Note);
        }

        return people.MakeGrownUp(book, spouseSex, married, origin.DynastyId, origin.Values ?? values);
    }

    // Not for spouses from outside: a member of these families without parents would be a mistake
    // (who marries between the families is chosen by "Marry another family").
    private HashSet<string> OwnDynasties()
    {
        return families.Where(family => family.Lineage != null).Select(family => family.Lineage!.Id).ToHashSet(StringComparer.Ordinal);
    }

    // A spouse who is in the map already: only the marriage is new.
    private Couple JoinFromMap(Character member, Character spouse, double married)
    {
        joined.Add(spouse);
        int family = familyOf[member.Id];
        if (!families.Exists(other => other.Lineage?.Id == spouse.LineageId))
        {
            mapSpouses.RememberValues(spouse, married, valuesOfFamily[family]);
        }

        return AddMarriage(member, spouse, married, out _);
    }
}
