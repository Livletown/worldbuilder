// LineageGeneratorMatches.cs
//
// WHAT: another part of the LineageGenerator class ("partial class"): the
// marriages with people who are ALREADY IN THE MAP, members of the families
// (lineages) the user ticked (the project owner's request, 0.70.0).
//
// WHO CAN BE CHOSEN: a member of a ticked family, of the other sex, whose
// birth is known, and who
//   - is not taken: no marriage in the map (even a finished one), no child
//     born in wedlock whose two parents are known (they count as a couple
//     whose wedding was not written down), and not chosen earlier in this run;
//   - belongs to another family than the descendant they marry;
//   - has a marriage age in the same year as the descendant (WeddingYears.cs).
//     A person without a known death is taken to reach the longest lifespan;
//   - is not too closely related: never brother and sister, uncle and niece
//     or a forebear (Kinship.AreCloseKin), and no shared ancestor within the
//     generations avoided.
// One of those who fit is drawn at random. When nobody fits, the spouse is
// a new person, as without this choice, and the note counts these cases.
//
// WHAT CHANGES FOR THE PERSON CHOSEN: nothing but the new marriage. Their
// name, dates, family and values stay as the user wrote them.
//
// THE CHILDREN follow the lineages' own rules, so a daughter's children
// usually join her husband's family. Children who join a family of the map
// take that family's values (culture...), seen on the first person who
// married in, instead of the founder's (inferred). The founder's value is
// used where that person has none, so nobody loses a culture.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes the descendants of one couple (see LineageGenerator.cs).</summary>
public sealed partial class LineageGenerator
{
    // The people of the ticked families who can still be chosen, in the book's order.
    private readonly List<Character> free = new List<Character>();

    // The ancestors of these people, worked out when first needed (the map does not change during a run).
    private readonly Dictionary<string, Dictionary<string, int>> ancestorsOfFree = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);

    // Lineage ID -> the values of its members, for the families of the map that were married into.
    private readonly Dictionary<string, List<CharacterValue>> valuesByLineage = new Dictionary<string, List<CharacterValue>>(StringComparer.Ordinal);

    // The people of the map who marry in this run, with their slots.
    private readonly List<(string Slot, Character Person)> joined = new List<(string Slot, Character Person)>();
    private int foundNobody;

    /// <summary>
    /// The members of some families who could marry someone generated, whatever
    /// their age (see "who can be chosen" in LineageGeneratorMatches.cs).
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="lineageIds">The families' lineage IDs.</param>
    /// <param name="marriageAge">The youngest marriage age: whoever died before it is left out.</param>
    /// <returns>A new list, in the book's order.</returns>
    public static List<Character> UnmarriedMembers(CharacterBook book, IReadOnlyCollection<string> lineageIds, int marriageAge)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(lineageIds);
        HashSet<string> wanted = new HashSet<string>(lineageIds, StringComparer.Ordinal);
        List<Character> found = new List<Character>();
        foreach (Character person in book.Characters)
        {
            if (person.LineageId != null && wanted.Contains(person.LineageId) && person.Sex != Sex.Unknown
                && person.Birth.Number != null && !DiedBefore(person, marriageAge) && !IsTaken(book, person))
            {
                found.Add(person);
            }
        }

        return found;
    }

    private static bool DiedBefore(Character person, int age)
    {
        return person.Death.Number != null && person.Death.Number.Value - person.Birth.Number!.Value <= age;
    }

    // True for someone who has, or had, a spouse (see "is not taken" in the file header).
    private static bool IsTaken(CharacterBook book, Character person)
    {
        if (book.MarriagesOf(person.Id).Count > 0)
        {
            return true;
        }

        foreach (Character child in book.ChildrenOf(person.Id, adoptive: false))
        {
            if (child.FatherId != null && child.MotherId != null && !child.OutOfWedlock)
            {
                return true;
            }
        }

        return false;
    }

    // Fills "free" at the start of the run. The founder never marries their
    // own descendant, and a locked spouse is not given to somebody else.
    private void ListFreePeople()
    {
        HashSet<string> reserved = new HashSet<string>(StringComparer.Ordinal) { request.FounderId };
        foreach (string slot in kept)
        {
            Character? person = request.Previous?.InSlot(slot);
            if (person != null)
            {
                reserved.Add(person.Id);
            }
        }

        foreach (Character person in UnmarriedMembers(request.Book, request.FamilyIds, settings.MarriageAgeMin))
        {
            if (!reserved.Contains(person.Id))
            {
                free.Add(person);
            }
        }
    }

    // Maybe a spouse from the ticked families, with the number of the
    // wedding; null when the descendant does not look there or finds nobody.
    private (Character Spouse, double Married)? FindInFamilies(Character descendant, double birth, double death)
    {
        // Without a ticked family nothing is drawn, so that seeds noted in
        // earlier versions still give the same families.
        if (request.FamilyIds.Count == 0 || !random.Chance(Math.Clamp(request.FamiliesPercent, 0, 100)))
        {
            return null;
        }

        Sex wanted = descendant.Sex == Sex.Female ? Sex.Male : Sex.Female;
        List<Character> candidates = new List<Character>();
        foreach (Character person in free)
        {
            (int earliest, int latest) = YearsWith(person, birth, death);
            if (person.Sex == wanted && person.LineageId != descendant.LineageId && earliest <= latest)
            {
                candidates.Add(person);
            }
        }

        // Kinship is slower to check than ages, so it is checked only on the person drawn.
        Dictionary<string, int> ancestors = Kinship.AncestorsOf(book, descendant, int.MaxValue);
        while (candidates.Count > 0)
        {
            int drawn = random.NextBelow(candidates.Count);
            Character candidate = candidates[drawn];
            Dictionary<string, int> theirs = AncestorsOfFree(candidate);
            if (!Kinship.AreCloseKin(ancestors, theirs) && !Kinship.AreRelated(ancestors, theirs, Math.Max(1, request.AvoidedKinship)))
            {
                free.Remove(candidate);
                (int earliest, int latest) = YearsWith(candidate, birth, death);
                return (candidate, Math.Max(birth, candidate.Birth.Number!.Value) + random.Between(earliest, latest));
            }

            candidates.RemoveAt(drawn);
        }

        if (death - birth > settings.MarriageAgeMin)
        {
            foundNobody++;  // a child who died young was not really looking
        }

        return null;
    }

    private (int Earliest, int Latest) YearsWith(Character person, double birth, double death)
    {
        double theirBirth = person.Birth.Number!.Value;
        double theirDeath = person.Death.Number ?? theirBirth + settings.LifespanMax;
        return WeddingYears.Between(settings, birth, death, theirBirth, theirDeath);
    }

    private Dictionary<string, int> AncestorsOfFree(Character person)
    {
        if (!ancestorsOfFree.TryGetValue(person.Id, out Dictionary<string, int>? found))
        {
            found = Kinship.AncestorsOf(request.Book, person, int.MaxValue);
            ancestorsOfFree[person.Id] = found;
        }

        return found;
    }

    // Records a person of the map who marries a descendant. They are not
    // added to the new people: they are in the map already.
    private void Join(string slot, Character person, double married)
    {
        joined.Add((slot, person));
        if (person.LineageId != null && person.LineageId != founderLineageId && !valuesByLineage.ContainsKey(person.LineageId))
        {
            List<CharacterValue> values = ValuesAt(person, null, married);
            foreach (CharacterValue value in startingValues)
            {
                if (!values.Exists(own => own.AttributeId == value.AttributeId))
                {
                    values.Add(value);
                }
            }

            valuesByLineage[person.LineageId] = values;
        }
    }

    // One person's (else their partner's) character values at a number, as
    // values "from the start": the founder's at their birth are given to
    // the people made (see ValuesOf).
    private List<CharacterValue> ValuesAt(Character person, Character? partner, double at)
    {
        List<CharacterValue> values = new List<CharacterValue>();
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            AttributeValue? value = person.ValueAt(attribute.Id, at) ?? partner?.ValueAt(attribute.Id, at);
            if (value != null)
            {
                values.Add(new CharacterValue(attribute.Id, null, value));
            }
        }

        return values;
    }

    // The values of the people made: those of the family they belong to when
    // it was married into, else the founder's.
    private IReadOnlyList<CharacterValue> ValuesOf(string? lineageId)
    {
        return lineageId != null && valuesByLineage.TryGetValue(lineageId, out List<CharacterValue>? values)
            ? values
            : startingValues;
    }

    private void NoteThoseWhoFoundNobody()
    {
        if (foundNobody > 0)
        {
            people.AddNote(foundNobody.ToString(CultureInfo.InvariantCulture)
                + " looked for a spouse in the families ticked but found nobody who is unmarried, of another family than their own, of a fitting age and not too closely related. New spouses were made instead.");
        }
    }
}
