// LineHeirs.cs
//
// WHAT: who is in line after a head, asked from "Next holder" (subset 1.10)
// under the law of the line.
//
// THREE THINGS ARE ADDED to that answer:
//   - the rivals of a line and their descendants are left out: after a coup,
//     the usurper's children never inherit from the king who was driven away;
//   - when nobody is named beforehand (an election), the winner is drawn among
//     the grown-ups in the order of the book, never by the letters of their IDs,
//     so that a seed gives the same history again;
//   - whoever already ruled or claimed in this run is no longer in line, nor
//     someone who would be older than the longest lifespan.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Asks who inherits (see the file header).</summary>
internal static class LineHeirs
{
    /// <summary>Everyone in line at a number, the first one first.</summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk (its office and the people left out).</param>
    /// <returns>A new list; people without a year of birth are not in it.</returns>
    public static List<Character> InLine(LineWorld world, string headId, double at, WalkOrder order)
    {
        // An office that does not exist has no holders: a house then follows the law alone.
        string office = order.OfficeId.Length > 0 ? order.OfficeId : "no office";
        Vacancy vacancy = new Vacancy(office, world.Person(headId), at);
        HashSet<string> leftOut = LeftOutOf(world.Book, headId, order);
        List<Character> line = NextHolder.LineOf(world.Book, vacancy, world.Settings.Law, new SeededRandom(0), leftOut);
        line.RemoveAll(person => person.Birth.Number == null || !world.MayBeAlive(person, at) || world.HadTheirTurn(person.Id) || (order.OnlyDynasty != null && person.LineageId != order.OnlyDynasty));
        return world.Settings.Law.NamesAnHeir ? line : InOrderOfTheBook(world.Book, line);
    }

    // The rivals and their descendants. Where the line itself descends from a rival, its own family stays in line.
    private static HashSet<string> LeftOutOf(CharacterBook book, string headId, WalkOrder order)
    {
        HashSet<string> all = new HashSet<string>(StringComparer.Ordinal);
        foreach (string rival in order.LeftOut)
        {
            HashSet<string> family = WithDescendants(book, new[] { rival });
            foreach (string own in new[] { order.FounderId, headId })
            {
                if (family.Contains(own))
                {
                    family.ExceptWith(WithDescendants(book, new[] { own }));
                }
            }

            all.UnionWith(family);
        }

        return all;
    }

    /// <summary>
    /// Who inherits: the first in line, or for an election one of the grown-ups drawn at random.
    /// </summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk.</param>
    /// <returns>The heir, or null when nobody is left.</returns>
    public static Character? Heir(LineWorld world, string headId, double at, WalkOrder order)
    {
        List<Character> line = InLine(world, headId, at, order);
        if (line.Count == 0)
        {
            return null;
        }

        if (world.Settings.Law.NamesAnHeir)
        {
            return line[0];
        }

        List<Character> grownUps = GrownUps(world, line, at);
        return grownUps.Count == 0 ? line[0] : grownUps[world.Random.NextBelow(grownUps.Count)];
    }

    /// <summary>The grown-ups of a list, in the order of the book.</summary>
    /// <param name="world">The people.</param>
    /// <param name="people">Some of them.</param>
    /// <param name="at">When.</param>
    /// <returns>A new list.</returns>
    public static List<Character> GrownUps(LineWorld world, IReadOnlyCollection<Character> people, double at)
    {
        List<Character> grownUps = people.Where(person => LifeSpan.AgeAt(person, at) >= world.Settings.GrownUpAge).ToList();
        return InOrderOfTheBook(world.Book, grownUps);
    }

    private static List<Character> InOrderOfTheBook(CharacterBook book, List<Character> people)
    {
        HashSet<string> wanted = people.Select(person => person.Id).ToHashSet(StringComparer.Ordinal);
        List<Character> found = new List<Character>();
        foreach (Character person in book.Characters)
        {
            if (wanted.Contains(person.Id))
            {
                found.Add(person);
            }
        }

        return found;
    }

    /// <summary>Some people and all who descend from them.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="ids">The people.</param>
    /// <returns>A new set of IDs.</returns>
    public static HashSet<string> WithDescendants(CharacterBook book, IReadOnlyList<string> ids)
    {
        HashSet<string> all = new HashSet<string>(ids, StringComparer.Ordinal);
        Queue<string> toVisit = new Queue<string>(all);
        while (toVisit.Count > 0)
        {
            string parent = toVisit.Dequeue();
            List<Character> children = book.ChildrenOf(parent, adoptive: false);
            children.AddRange(book.ChildrenOf(parent, adoptive: true));
            foreach (Character child in children)
            {
                if (all.Add(child.Id))
                {
                    toVisit.Enqueue(child.Id);
                }
            }
        }

        return all;
    }
}
