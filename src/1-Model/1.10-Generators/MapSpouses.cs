// MapSpouses.cs
//
// WHAT: finds a husband or wife among the people who are ALREADY IN THE MAP,
// members of the families (lineages) the user ticked (the project owner's
// request, 0.77.0). Both generators use it: descendants of one couple
// (LineageGenerator.cs) and of several (FamilySetGenerator.cs).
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
// married in, instead of the ancestor's (inferred). The ancestor's value is
// used where that person has none, so nobody loses a culture.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Finds spouses among the map's own characters, for one run of a generator (see the file header).</summary>
public sealed class MapSpouses
{
    private readonly CharacterBook map;
    private readonly LineageSettings settings;
    private readonly SeededRandom random;
    private readonly int percent;
    private readonly int avoidedKinship;
    private readonly bool anyFamily;

    // The people of the ticked families who can still be chosen, in the book's order.
    private readonly List<Character> free = new List<Character>();

    // The ancestors of these people, worked out when first needed (the map does not change during a run).
    private readonly Dictionary<string, Dictionary<string, int>> ancestorsOfFree = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);

    // Lineage ID -> the values of its members, for the families of the map that were married into.
    private readonly Dictionary<string, List<CharacterValue>> valuesByLineage = new Dictionary<string, List<CharacterValue>>(StringComparer.Ordinal);
    private int foundNobody;

    /// <summary>Lists the people who can be chosen, at the start of a run.</summary>
    /// <param name="map">The map's characters, before the run.</param>
    /// <param name="settings">The numbers (already checked).</param>
    /// <param name="random">The random numbers of the run.</param>
    /// <param name="familyIds">The lineage IDs of the families ticked (none: nobody is ever found).</param>
    /// <param name="percent">How many of those who ask look in these families, in %.</param>
    /// <param name="avoidedKinship">Relatives who share an ancestor at most so many generations back may not marry.</param>
    /// <param name="reserved">The IDs of people who may not be chosen (the ancestors, a locked spouse).</param>
    internal MapSpouses(CharacterBook map, LineageSettings settings, SeededRandom random, IReadOnlyCollection<string> familyIds,
        int percent, int avoidedKinship, IReadOnlySet<string> reserved)
    {
        this.map = map;
        this.settings = settings;
        this.random = random;
        this.percent = Math.Clamp(percent, 0, 100);
        this.avoidedKinship = Math.Max(1, avoidedKinship);
        anyFamily = familyIds.Count > 0;
        foreach (Character person in UnmarriedMembers(map, familyIds, settings.MarriageAgeMin))
        {
            if (!reserved.Contains(person.Id))
            {
                free.Add(person);
            }
        }
    }

    /// <summary>What to tell the user when some people looked in vain, or "".</summary>
    internal string Note
    {
        get
        {
            return foundNobody == 0
                ? ""
                : foundNobody.ToString(CultureInfo.InvariantCulture)
                    + " looked for a spouse in the families ticked but found nobody who is unmarried, of another family than their own, of a fitting age and not too closely related. New spouses were made instead.";
        }
    }

    /// <summary>
    /// The members of some families who could marry someone generated, whatever
    /// their age (see "who can be chosen" in MapSpouses.cs).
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

    /// <summary>Maybe a spouse from the ticked families, who then cannot be chosen again.</summary>
    /// <param name="book">The characters so far, with the descendant's parents.</param>
    /// <param name="descendant">The person who marries.</param>
    /// <param name="birth">Their birth number (known or assumed).</param>
    /// <param name="death">Their death number (known or assumed).</param>
    /// <returns>The spouse and the number of the wedding; null when the descendant does not look there or finds nobody.</returns>
    internal (Character Spouse, double Married)? Find(CharacterBook book, Character descendant, double birth, double death)
    {
        // Without a ticked family nothing is drawn, so that seeds noted in
        // earlier versions still give the same families.
        if (!anyFamily || !random.Chance(percent))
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
            if (!Kinship.AreCloseKin(ancestors, theirs) && !Kinship.AreRelated(ancestors, theirs, avoidedKinship))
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
            found = Kinship.AncestorsOf(map, person, int.MaxValue);
            ancestorsOfFree[person.Id] = found;
        }

        return found;
    }

    /// <summary>Notes the values (culture...) of a person who marries in, for the children who join their family.</summary>
    /// <param name="person">The person of the map.</param>
    /// <param name="married">The number of the wedding: the values held then count.</param>
    /// <param name="fallback">The values used for the attributes this person has none of.</param>
    internal void RememberValues(Character person, double married, IReadOnlyList<CharacterValue> fallback)
    {
        if (person.LineageId == null || valuesByLineage.ContainsKey(person.LineageId))
        {
            return;
        }

        List<CharacterValue> values = ValuesAt(map, person, null, married);
        foreach (CharacterValue value in fallback)
        {
            if (!values.Exists(own => own.AttributeId == value.AttributeId))
            {
                values.Add(value);
            }
        }

        valuesByLineage[person.LineageId] = values;
    }

    /// <summary>The values of a family of the map that was married into.</summary>
    /// <param name="lineageId">The family's lineage ID, or null.</param>
    /// <returns>The values, or null when nobody of this family married in.</returns>
    internal IReadOnlyList<CharacterValue>? ValuesOf(string? lineageId)
    {
        return lineageId != null && valuesByLineage.TryGetValue(lineageId, out List<CharacterValue>? values) ? values : null;
    }

    /// <summary>One person's (else their partner's) character values at a number, as values "from the start".</summary>
    /// <param name="book">The characters (for the attributes).</param>
    /// <param name="person">The person.</param>
    /// <param name="partner">Whose value is used where the person has none, or null.</param>
    /// <param name="at">The number.</param>
    /// <returns>A new list.</returns>
    internal static List<CharacterValue> ValuesAt(CharacterBook book, Character person, Character? partner, double at)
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
}
