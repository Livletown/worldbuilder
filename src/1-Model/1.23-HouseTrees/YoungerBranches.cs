// YoungerBranches.cs
//
// WHAT: for the houses made "Everyone": the younger children, who are not heads,
// marry and have children too, generation after generation, up to the last year.
//
// A HOUSE THAT DIES OUT has no member after its last year: the last members of its
// younger branches die before it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.HouseTrees;

/// <summary>Makes the families of the younger children (see the file header).</summary>
internal static class YoungerBranches
{
    /// <summary>The most people made in one run: more would take many seconds, and nobody reads them.</summary>
    public const int MostPeople = 2000;

    /// <summary>Makes them.</summary>
    /// <param name="world">The people; its settings are those of the house.</param>
    /// <param name="dynastyId">The house.</param>
    /// <param name="until">The last year of the house or of the tree.</param>
    /// <param name="diesOut">True when nobody of the house is left after it.</param>
    public static void Make(LineWorld world, string dynastyId, double until, bool diesOut)
    {
        LineageSettings numbers = world.Settings.Numbers;
        Queue<string> toVisit = new Queue<string>();
        foreach (Character person in world.Book.MembersOf(dynastyId))
        {
            if (world.MayChange(person.Id) && !world.IsHead(person.Id))
            {
                toVisit.Enqueue(person.Id);
            }
        }

        while (toVisit.Count > 0)
        {
            string id = toVisit.Dequeue();
            if (diesOut)
            {
                DieBefore(world, id, until);
            }

            if (world.Book.Characters.Count > MostPeople)
            {
                world.AddNote("Stopped at " + MostPeople + " people: make fewer houses full.");
                return;
            }

            Character person = world.Person(id);
            double grownUp = person.Birth.Number!.Value + numbers.MarriageAgeMin;
            bool marries = grownUp < until && person.Death.Number > grownUp && world.Random.Chance(numbers.MarryPercent);
            if (!marries || world.Book.MarriagesOf(id).Count > 0 || !world.Settles(id))
            {
                continue;
            }

            // This person had no children before: IsHead and MarriagesOf left out everyone who has a family.
            new HeadFamily(world, id).Make(null, mayHaveChildren: true);
            List<Character> children = world.Book.ChildrenOf(id, adoptive: false);
            children.AddRange(world.Book.ChildrenOf(id, adoptive: true));
            foreach (Character child in children)
            {
                if (child.LineageId == dynastyId)
                {
                    toVisit.Enqueue(child.Id);
                }
            }
        }
    }

    /// <summary>Someone made in this run dies before the last year of their house, so that a child born after a father's death still fits in it.</summary>
    /// <param name="world">The people.</param>
    /// <param name="id">The person.</param>
    /// <param name="until">The last year.</param>
    public static void DieBefore(LineWorld world, string id, double until)
    {
        double death = world.Person(id).Death.Number ?? until;
        double earliest = world.BirthOf(id);
        foreach (Character child in world.Book.ChildrenOf(id, adoptive: false))
        {
            earliest = Math.Max(earliest, child.Birth.Number ?? earliest);
        }

        foreach (Marriage marriage in world.Book.MarriagesOf(id))
        {
            earliest = Math.Max(earliest, marriage.Married.Number ?? earliest);
        }

        if (death > until && world.MayChange(id))
        {
            world.SetDeath(id, Math.Max(earliest, until - world.Random.Between(1, world.Settings.FewYears)));
        }
    }
}
