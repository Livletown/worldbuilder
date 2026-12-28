// HouseMembers.cs
//
// WHAT: finds a member of a house who can marry, or found a branch, in a given year;
// or makes one: a younger child of one of its heads.
//
// WHO FITS: grown up and not too old that year, alive for some years more, never
// married, and not a head. People of the map can marry (only the marriage is
// new), but they never leave their house, so a branch is founded by someone new.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Finds or makes members (see the file header).</summary>
internal static class HouseMembers
{
    /// <summary>A member who can marry, or found a branch, that year.</summary>
    /// <param name="world">The people.</param>
    /// <param name="dynastyId">The house.</param>
    /// <param name="sex">The sex needed.</param>
    /// <param name="year">When.</param>
    /// <param name="mustBeNew">True when only people made in this run count (they change house).</param>
    /// <param name="notKinOf">Someone they must not be closely related to, or null.</param>
    /// <returns>Their ID, or null when nobody can be found or made.</returns>
    public static string? FindOrMake(LineWorld world, string dynastyId, Sex sex, double year, bool mustBeNew, string? notKinOf)
    {
        LineageSettings numbers = world.Settings.Numbers;
        List<Character> fitting = new List<Character>();
        foreach (Character person in world.Book.MembersOf(dynastyId))
        {
            double? age = person.Birth.Number == null ? null : year - person.Birth.Number.Value;
            bool rightAge = age >= world.Settings.GrownUpAge && age <= numbers.MarriageAgeMax + world.Settings.FewYears;
            bool free = !world.IsHead(person.Id) && world.Book.MarriagesOf(person.Id).Count == 0 && world.Book.ChildrenOf(person.Id, adoptive: false).Count == 0;
            bool known = !mustBeNew || world.MayChange(person.Id);
            if (person.Sex == sex && rightAge && free && known && LifeSpan.IsAliveAt(person, year + 1) && !AreKin(world, person.Id, notKinOf))
            {
                fitting.Add(person);
            }
        }

        if (fitting.Count > 0)
        {
            return fitting[world.Random.NextBelow(fitting.Count)].Id;
        }

        return MakeChild(world, dynastyId, sex, year, notKinOf);
    }

    // A younger child of a head of the house (or of anyone of the map who is in it), of a marriage age that year.
    private static string? MakeChild(LineWorld world, string dynastyId, Sex sex, double year, string? notKinOf)
    {
        LineageSettings numbers = world.Settings.Numbers;
        List<Character> parents = world.Book.MembersOf(dynastyId);
        parents.RemoveAll(person => person.Birth.Number == null || (world.MayChange(person.Id) && !world.IsHead(person.Id)));
        parents.Reverse();  // the youngest generation first: a brother of the present head
        double last = year - world.Settings.GrownUpAge;
        foreach (Character parent in parents)
        {
            if (AreKin(world, parent.Id, notKinOf) || ChildrenGoElsewhere(world, parent.Id, dynastyId))
            {
                continue;
            }

            BirthYears years = new BirthYears(Math.Max(year - numbers.MarriageAgeMax - world.Settings.FewYears, EldestBirth(world, parent.Id, last)), last);
            Character? child = new HeadFamily(world, parent.Id).AddChild(sex, years, year);
            if (child?.LineageId == dynastyId)
            {
                return child.Id;
            }
        }

        return null;
    }

    // The children of this member belong to another house: a couple who founded one, or a daughter with a husband of another dynasty.
    private static bool ChildrenGoElsewhere(LineWorld world, string parentId, string dynastyId)
    {
        // All of them: one child alone may have left to found a branch.
        List<Character> children = world.Book.ChildrenOf(parentId, adoptive: false);
        if (children.Count > 0 && children.TrueForAll(child => child.LineageId != dynastyId))
        {
            return true;
        }

        bool isMother = world.Person(parentId).Sex == Sex.Female;
        return world.Book.MarriagesOf(parentId).Exists(marriage =>
        {
            string spouse = marriage.OtherThan(parentId);
            return LineageInheritance.LineageOfChild(world.Book, isMother ? spouse : parentId, isMother ? parentId : spouse) != dynastyId;
        });
    }

    // After the eldest child, so that the new one is a younger child, when that leaves a year.
    private static double EldestBirth(LineWorld world, string parentId, double last)
    {
        List<Character> children = world.Book.ChildrenOf(parentId, adoptive: false);
        double after = children.Count > 0 && children[0].Birth.Number != null ? children[0].Birth.Number!.Value + 1 : double.NegativeInfinity;
        return after <= last ? after : double.NegativeInfinity;
    }

    private static bool AreKin(LineWorld world, string id, string? otherId)
    {
        if (otherId == null)
        {
            return false;
        }

        Dictionary<string, int> mine = Kinship.AncestorsOf(world.Book, id, 3);
        Dictionary<string, int> theirs = Kinship.AncestorsOf(world.Book, otherId, 3);
        return Kinship.AreCloseKin(mine, theirs) || Kinship.AreRelated(mine, theirs, 2);
    }
}
