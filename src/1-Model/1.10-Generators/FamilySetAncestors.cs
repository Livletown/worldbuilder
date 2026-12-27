// FamilySetAncestors.cs
//
// WHAT: another part of the FamilySetGenerator class ("partial class"): the
// families that begin with people ALREADY IN THE MAP, the ancestors the user
// chose (the project owner's request, 0.77.0: "generate the families of an
// oligarchy, so that the lords share a common set of ancestors").
//
// EACH ANCESTOR BEGINS ONE FAMILY with their latest spouse; without one,
// they marry someone from the families ticked or someone new. Children they
// already have stay as they are and are not continued.
//
// How they and their descendants meet, even when the ancestors lived at
// different times: FamilySetTimeline.cs.
//
// WHICH FAMILY SOMEONE BELONGS TO is remembered by number here, and not
// taken from their lineage: two ancestors may belong to the same dynasty,
// and their descendants are still two families that may marry.
//
// WHO DESCENDS FROM WHOM is kept as one bit for each founding couple (bit 0
// for the first...) in a 64-bit number: joining the ancestors of both
// parents is then one "or" ("|"), and 50 families fit.

using System;
using System.Collections.Generic;
using System.Numerics;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see FamilySetGenerator.cs).</summary>
public sealed partial class FamilySetGenerator
{
    // Person's ID -> the place of their family in "families" (only members, not spouses from outside).
    private readonly Dictionary<string, int> familyOf = new Dictionary<string, int>(StringComparer.Ordinal);

    // Person's ID -> the founding couples they descend from, one bit each (see the file header).
    private readonly Dictionary<string, ulong> founderBits = new Dictionary<string, ulong>(StringComparer.Ordinal);

    // The values (culture...) of each family, at the same place as in "families".
    private readonly List<List<CharacterValue>> valuesOfFamily = new List<List<CharacterValue>>();

    // ID of an ancestor's spouse -> the birth number assumed when the map has none.
    private readonly Dictionary<string, double> spouseBirths = new Dictionary<string, double>(StringComparer.Ordinal);

    // One founding couple for each ancestor; those who died too young to marry are noted and left out.
    private List<Couple> MakeAncestorCouples(List<AncestorCouple> ancestors)
    {
        List<Couple> couples = new List<Couple>();
        foreach (AncestorCouple ancestor in ancestors)
        {
            Character founder = ancestor.Founder;
            double birth = BirthOf(founder);
            if (AncestorCouples.DiedTooYoung(ancestor, birth, settings))
            {
                people.AddNote(book.ShortNameOf(founder) + " died before the youngest marriage age: no family begins with them.");
                continue;
            }

            BeginFamily(new FamilyOfSet(book.FindLineage(founder.LineageId), founder.Id, false), MapSpouses.ValuesAt(book, founder, ancestor.Partner, birth));
            if (ancestor.Partner != null)
            {
                spouseBirths[ancestor.Partner.Id] = birth;  // only read when their own birth is unknown
                double married = ancestor.Marriage?.Married.Number ?? birth + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax);
                couples.Add(CoupleOf(founder, ancestor.Partner, married));
            }
            else
            {
                couples.Add(MarryAncestor(founder, birth));
            }
        }

        return couples;
    }

    // A spouse for an ancestor who has none. The wedding is before their
    // death even when they died young (see LineageGeneratorPeople.cs).
    private Couple MarryAncestor(Character founder, double birth)
    {
        double death = DeathOf(founder);
        double freeFrom = birth;  // after the last divorce, if any
        foreach (Marriage earlier in book.MarriagesOf(founder.Id))
        {
            freeFrom = Math.Max(freeFrom, (earlier.Divorced.Number ?? birth) + 1);
        }

        (Character Spouse, double Married)? match = mapSpouses.Find(book, founder, birth, death);
        if (match != null && match.Value.Married >= freeFrom)
        {
            return JoinFromMap(founder, match.Value.Spouse, match.Value.Married);
        }

        double married = Math.Max(freeFrom, birth + random.Between(settings.MarriageAgeMin, settings.MarriageAgeMax));
        if (married >= death)
        {
            married = Math.Max(birth + settings.MarriageAgeMin, death - 1);
        }

        return MarryNewPerson(founder, married);
    }

    // Records a family that begins, with the values of its members.
    private void BeginFamily(FamilyOfSet family, List<CharacterValue> values)
    {
        familyOf[family.FounderId] = families.Count;
        families.Add(family);
        valuesOfFamily.Add(values);
    }

    // The family a child belongs to: the parent's who is a member of one;
    // when both are, the one whose lineage the child joined (the father's
    // when both lineages are the same).
    private int FamilyOfChild(Character child)
    {
        int? found = null;
        bool sameLineage = false;
        foreach (string parentId in child.AllParentIds())
        {
            if (!familyOf.TryGetValue(parentId, out int family))
            {
                continue;
            }

            bool parentGaveLineage = book.Find(parentId)?.LineageId == child.LineageId;
            if (found == null || (!sameLineage && parentGaveLineage))
            {
                found = family;
                sameLineage = parentGaveLineage;
            }
        }

        return found ?? throw new InvalidOperationException("A child was made without a parent in a family.");
    }

    // The founding couples a person descends from (themselves included when they founded one).
    private ulong FounderBitsOf(Character person)
    {
        if (founderBits.TryGetValue(person.Id, out ulong known))
        {
            return known;
        }

        ulong bits = 0;
        foreach (string id in Kinship.AncestorsOf(book, person, int.MaxValue).Keys)
        {
            if (founderBits.TryGetValue(id, out ulong older))
            {
                bits |= older;  // someone met before already knows all of theirs
            }

            for (int i = 0; i < families.Count; i++)
            {
                if (families[i].FounderId == id)
                {
                    bits |= 1UL << i;
                }
            }
        }

        founderBits[person.Id] = bits;
        return bits;
    }

    // How the people of the last generation share the founding couples.
    private SharedAncestry AncestryOf(List<Character> lastGeneration)
    {
        int total = 0;
        int fromAll = 0;
        foreach (Character person in lastGeneration)
        {
            int count = BitOperations.PopCount(FounderBitsOf(person));
            total += count;
            if (count == families.Count)
            {
                fromAll++;
            }
        }

        return new SharedAncestry(lastGeneration.Count, lastGeneration.Count == 0 ? 0 : (double)total / lastGeneration.Count, fromAll);
    }

    // The people who fit, in groups to try one after the other: with "mix",
    // first those who, together with this person, descend from the most
    // founding couples, so that their children do too; else all in one group.
    private List<List<Character>> InOrderOfMixing(Character person, List<Character> candidates)
    {
        if (!request.MixAncestors)
        {
            return new List<List<Character>> { candidates };
        }

        ulong own = FounderBitsOf(person);
        List<List<Character>> byCount = new List<List<Character>>();
        for (int count = 0; count <= families.Count; count++)
        {
            byCount.Add(new List<Character>());
        }

        foreach (Character candidate in candidates)
        {
            byCount[BitOperations.PopCount(own | FounderBitsOf(candidate))].Add(candidate);
        }

        byCount.Reverse();
        return byCount;
    }
}
