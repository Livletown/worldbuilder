// SpouseFinder.cs
//
// WHAT: finds a husband or wife who belongs to a dynasty (SpouseChoices.cs, subset
// 1.10; the project owner's wish), for anyone a line, a tree of houses or a
// family needs one for:
//   1. someone who exists already and is free: a younger child of another house
//      made in this run, or an unmarried person of the map;
//   2. else a new member of a dynasty (SpouseDynasties.cs), made by the caller.
//
// WHO IS FREE: never married, no child, not the head of a line, of another
// dynasty, of a marriage age that year, not closely related (first cousins
// included), and not waited for elsewhere (LineWorld.Reserved).
//
// SHARED BY EVERY ATTEMPT (Attempts.cs): it only holds the list of free people
// of the map, which never changes.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Finds husbands and wives with a dynasty (see the file header).</summary>
internal sealed class SpouseFinder
{
    private const int KinshipAvoided = 2;  // generations up to a shared ancestor: first cousins do not marry

    private readonly LineageSettings numbers;
    private readonly List<Character> freeOnMap;

    /// <summary>Lists the free people of the map.</summary>
    /// <param name="map">The map's characters.</param>
    /// <param name="settings">The choices, whose numbers are checked.</param>
    public SpouseFinder(CharacterBook map, LineSettings settings)
    {
        numbers = settings.Numbers;
        Dynasties = new SpouseDynasties(settings.Spouses, numbers, settings.Naming, map);
        bool marriesThem = settings.Spouses.Percent > 0 && settings.Spouses.MarryPeopleOfTheMap;
        List<string> allowed = map.Lineages.Where(dynasty => marriesThem && Dynasties.Allows(dynasty.Id)).Select(dynasty => dynasty.Id).ToList();
        freeOnMap = MapSpouses.UnmarriedMembers(map, allowed, numbers.MarriageAgeMin);
    }

    /// <summary>Chooses the dynasty of new husbands and wives.</summary>
    public SpouseDynasties Dynasties { get; }

    /// <summary>Someone who exists already and can marry a person in a given year.</summary>
    /// <param name="world">The people.</param>
    /// <param name="partner">Whom they marry.</param>
    /// <param name="sex">The sex wanted.</param>
    /// <param name="year">The year of the wedding.</param>
    /// <param name="childYears">When a child must be born to them, or null.</param>
    /// <returns>The person, of the map or made in this run; null when nobody fits.</returns>
    public Character? Free(LineWorld world, Character partner, Sex sex, double year, BirthYears? childYears)
    {
        List<Character> candidates = freeOnMap.FindAll(person => !world.Reserved.Contains(person.Id));
        candidates.AddRange(world.Book.Characters.Where(person => world.MayChange(person.Id) && person.LineageId != null && Dynasties.Allows(person.LineageId)));
        candidates.RemoveAll(person => person.Id == partner.Id || person.Sex != sex || person.LineageId == partner.LineageId || !Fits(world, person, year, childYears));
        candidates.RemoveAll(person => world.IsHead(person.Id) || world.Book.MarriagesOf(person.Id).Count > 0 || HasChildren(world.Book, person.Id));

        if (sex == Sex.Male)
        {
            candidates.RemoveAll(person => world.DyingOut.Contains(person.LineageId!));
        }

        // Kinship is slower to check than ages, so it is checked only on the person drawn.
        Dictionary<string, int> ancestors = Kinship.AncestorsOf(world.Book, partner, int.MaxValue);
        while (candidates.Count > 0)
        {
            int drawn = world.Random.NextBelow(candidates.Count);
            Character found = candidates[drawn];
            Dictionary<string, int> theirs = Kinship.AncestorsOf(world.MayChange(found.Id) ? world.Book : world.Map, found, int.MaxValue);
            if (!Kinship.AreCloseKin(ancestors, theirs) && !Kinship.AreRelated(ancestors, theirs, KinshipAvoided))
            {
                return found;
            }

            candidates.RemoveAt(drawn);
        }

        return null;
    }

    private static bool HasChildren(CharacterBook book, string id)
    {
        return book.ChildrenOf(id, adoptive: false).Count > 0 || book.ChildrenOf(id, adoptive: true).Count > 0;
    }

    // Of a marriage age at the wedding, alive after it, and able to have the child needed.
    private bool Fits(LineWorld world, Character person, double year, BirthYears? childYears)
    {
        double birth = person.Birth.Number!.Value;
        double age = year - birth;
        if (age < numbers.MarriageAgeMin || age > numbers.MarriageAgeMax + world.Settings.FewYears || !world.MayBeAlive(person, year + 1))
        {
            return false;
        }

        double last = person.Death.Number ?? (birth + numbers.LifespanMax);
        if (person.Sex == Sex.Female)
        {
            last = Math.Min(last, birth + numbers.LastChildAge);
        }

        return childYears == null || Math.Ceiling(Math.Max(year + 1, childYears.First)) <= Math.Floor(Math.Min(last, childYears.Last));
    }
}
