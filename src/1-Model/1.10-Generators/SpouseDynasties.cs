// SpouseDynasties.cs
//
// WHAT: decides which dynasty a NEW husband or wife belongs to (SpouseChoices.cs).
// The person is then a member whose parents are not known.
//
// THE SAME FEW HOUSES COME BACK: with n dynasties to choose from, a new one is made
// once in n + 1 times. So the first wedding makes a house, the next ones often
// take someone from it again, as neighbours did, and the list of dynasties
// stays short.
//
// ONLY DYNASTIES THAT EXIST THAT YEAR: one that has a member alive then, or no
// member with a year of birth and no later founding. A house known only by its
// daughters who married is not gone when the last one dies: it still counts for
// the length of a life. The dynasties the user picks are always taken.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>Where a new husband or wife comes from.</summary>
/// <param name="DynastyId">Their dynasty, or null for none.</param>
/// <param name="Made">The dynasty when it is new: the caller adds it to the book before the person.</param>
/// <param name="Values">The culture, faith... of its members, or null to take the partner's.</param>
/// <param name="Note">A remark for the user, or "".</param>
internal sealed record SpouseOrigin(string? DynastyId, Lineage? Made, IReadOnlyList<CharacterValue>? Values, string Note)
{
    /// <summary>Someone without a dynasty.</summary>
    public static SpouseOrigin Nowhere { get; } = new SpouseOrigin(null, null, null, "");
}

/// <summary>Chooses the dynasty of new husbands and wives (see the file header).</summary>
internal sealed class SpouseDynasties
{
    private readonly SpouseChoices choices;
    private readonly LineageSettings numbers;
    private readonly DynastyNaming naming;
    private readonly CharacterBook map;

    // Dynasty -> its members on the map: listed once, because the map may hold thousands of people.
    private readonly Dictionary<string, List<Character>> onMap = new Dictionary<string, List<Character>>(StringComparer.Ordinal);

    /// <summary>Prepares it for one run.</summary>
    /// <param name="choices">The user's choices.</param>
    /// <param name="numbers">How long people live (checked).</param>
    /// <param name="naming">How new dynasties are named.</param>
    /// <param name="map">The map's characters before the run: they say which dynasties are new.</param>
    public SpouseDynasties(SpouseChoices choices, LineageSettings numbers, DynastyNaming naming, CharacterBook map)
    {
        this.choices = choices;
        this.numbers = numbers;
        this.naming = naming;
        this.map = map;
        Group(map.Characters, onMap);
    }

    /// <summary>Draws whether this husband or wife comes from a dynasty at all. At 0 and 100 % nothing is drawn, so that older seeds stay valid.</summary>
    /// <param name="random">The random numbers.</param>
    /// <returns>True when they do.</returns>
    public bool IsWanted(SeededRandom random)
    {
        return choices.Percent >= 100 || (choices.Percent > 0 && random.Chance(choices.Percent));
    }

    /// <summary>
    /// False for the husband of an ancestor whose descendants are made: with a dynasty
    /// of his own, all of them would belong to his, and none to hers.
    /// </summary>
    /// <param name="book">The characters so far.</param>
    /// <param name="partner">Whom the new person marries.</param>
    /// <param name="isAncestor">True when the partner begins a family.</param>
    /// <returns>True when the new person may come from a dynasty.</returns>
    public bool MayGiveOne(CharacterBook book, Character partner, bool isAncestor)
    {
        return !isAncestor || partner.Sex != Sex.Female || book.FindLineage(partner.LineageId)?.Rule == LineageRule.Mother;
    }

    /// <summary>True when the choices allow someone of a dynasty.</summary>
    /// <param name="dynastyId">The dynasty.</param>
    /// <returns>True or false.</returns>
    public bool Allows(string dynastyId)
    {
        return choices.Source switch
        {
            SpouseSource.MapDynasties => map.FindLineage(dynastyId) != null,
            SpouseSource.NewDynasties => map.FindLineage(dynastyId) == null,
            SpouseSource.Chosen => choices.DynastyIds.Contains(dynastyId),
            _ => true,
        };
    }

    /// <summary>The dynasty of a new husband or wife.</summary>
    /// <param name="book">The characters so far.</param>
    /// <param name="partner">Whom they marry: their own dynasty is left out.</param>
    /// <param name="year">When.</param>
    /// <param name="random">The random numbers.</param>
    /// <param name="leftOut">Dynasties that are not possible, or null.</param>
    /// <returns>Where they come from; nowhere when no dynasty is possible.</returns>
    public SpouseOrigin Choose(CharacterBook book, Character partner, double year, SeededRandom random, IReadOnlySet<string>? leftOut = null)
    {
        Dictionary<string, List<Character>> made = new Dictionary<string, List<Character>>(StringComparer.Ordinal);
        Group(book.Characters.Where(person => map.Find(person.Id) == null), made);
        Lineage? own = book.FindLineage(partner.LineageId);
        List<Lineage> possible = book.Lineages.Where(dynasty => dynasty.Id != partner.LineageId && !HasNameOf(dynasty, own) && Allows(dynasty.Id) && leftOut?.Contains(dynasty.Id) != true
            && (choices.Source == SpouseSource.Chosen || Exists(dynasty, MembersOf(dynasty.Id, made), year))).ToList();
        bool mayBeNew = choices.Source is SpouseSource.AnyDynasty or SpouseSource.NewDynasties;
        if (possible.Count == 0 && !mayBeNew)
        {
            return SpouseOrigin.Nowhere;
        }

        // One number more than there are dynasties: the last one stands for a new dynasty.
        int drawn = random.NextBelow(possible.Count + (mayBeNew ? 1 : 0));
        if (drawn < possible.Count)
        {
            return new SpouseOrigin(possible[drawn].Id, null, ValuesOf(book, MembersOf(possible[drawn].Id, made), year), "");
        }

        (Lineage founded, string note) = NewDynasty.Make(book, naming, partner, "", year, random);
        return new SpouseOrigin(founded.Id, founded, null, note);
    }

    // Two dynasties of the map may have one name: a wedding between them looks like one within the family.
    private bool HasNameOf(Lineage dynasty, Lineage? own)
    {
        return own != null && choices.Source != SpouseSource.Chosen && string.Equals(dynasty.FullName, own.FullName, StringComparison.OrdinalIgnoreCase);
    }

    private static void Group(IEnumerable<Character> people, Dictionary<string, List<Character>> groups)
    {
        foreach (Character person in people)
        {
            if (person.LineageId == null)
            {
                continue;
            }

            if (!groups.TryGetValue(person.LineageId, out List<Character>? members))
            {
                members = new List<Character>();
                groups[person.LineageId] = members;
            }

            members.Add(person);
        }
    }

    // The members of a dynasty: those of the map, then those made in this run.
    private List<Character> MembersOf(string dynastyId, Dictionary<string, List<Character>> made)
    {
        List<Character> members = new List<Character>(onMap.GetValueOrDefault(dynastyId) ?? new List<Character>());
        members.AddRange(made.GetValueOrDefault(dynastyId) ?? new List<Character>());
        return members;
    }

    private bool Exists(Lineage dynasty, List<Character> members, double year)
    {
        members.RemoveAll(member => member.Birth.Number == null);
        if (members.Count == 0)
        {
            return !(dynasty.Founded.Number > year);
        }

        // Known only by those who married out of it (see the file header).
        bool onlySeenAtWeddings = map.FindLineage(dynasty.Id) == null && members.TrueForAll(member => member.AllParentIds().Count == 0);
        double longer = onlySeenAtWeddings ? numbers.LifespanMax : 0;
        return members.Exists(member => member.Birth.Number <= year && year < (member.Death.Number ?? (member.Birth.Number + numbers.LifespanMax)) + longer);
    }

    // The culture, faith... of the first member alive that year.
    private static List<CharacterValue>? ValuesOf(CharacterBook book, List<Character> members, double year)
    {
        Character? member = members.Find(one => one.Values.Count > 0 && LifeSpan.IsAliveAt(one, year));
        return member == null ? null : MapSpouses.ValuesAt(book, member, null, year);
    }
}
