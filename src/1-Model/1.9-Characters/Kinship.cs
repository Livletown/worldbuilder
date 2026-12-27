// Kinship.cs
//
// WHAT: tells whether two people are related, and how closely: the nearest
// ancestor they share, counted in generations. The generators of
// families (subset 1.10) use it to avoid marriages between relatives.
//
// HOW IT IS COUNTED: a person is 0 generations above themselves, their
// parents 1, their grandparents 2... For an ancestor shared by two people,
// the LARGER of the two counts is kept. So the answer is
//   1 for brother and sister (or parent and child),
//   2 for first cousins (and uncle and niece),
//   3 for second cousins...
// This is the "computation by generations" of the older Catholic canon law
// (established): the Fourth Lateran Council of 1215 forbade marriages up to
// the fourth degree counted this way.
//
// ADOPTIVE PARENTS COUNT AS PARENTS (inferred): by blood an adopted child is
// no relative, but a marriage between adoptive brother and sister would
// surprise the user more than one marriage fewer.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>How closely two people are related (see the file header).</summary>
public static class Kinship
{
    /// <summary>A person and their ancestors, each with how many generations above the person they stand (the shortest way up).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="characterId">The person's ID.</param>
    /// <param name="generations">How many generations to climb (0 gives the person alone).</param>
    /// <returns>ID to generations: the person 0, a parent 1, a grandparent 2...</returns>
    public static Dictionary<string, int> AncestorsOf(CharacterBook book, string characterId, int generations)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characterId);
        Character? known = book.Find(characterId);
        return known == null
            ? new Dictionary<string, int>(StringComparer.Ordinal) { [characterId] = 0 }
            : AncestorsOf(book, known, generations);
    }

    /// <summary>Like the other AncestorsOf, for a person who may not be in the book yet (a child just made); their parents must be.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="character">The person.</param>
    /// <param name="generations">How many generations to climb (int.MaxValue for all of them).</param>
    /// <returns>ID to generations: the person 0, a parent 1, a grandparent 2...</returns>
    public static Dictionary<string, int> AncestorsOf(CharacterBook book, Character character, int generations)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(character);
        Dictionary<string, int> found = new Dictionary<string, int>(StringComparer.Ordinal) { [character.Id] = 0 };
        List<string> level = new List<string> { character.Id };
        for (int above = 1; above <= generations && level.Count > 0; above++)
        {
            List<string> next = new List<string>();
            foreach (string id in level)
            {
                Character? person = id == character.Id ? character : book.Find(id);
                if (person == null)
                {
                    continue;
                }

                foreach (string parentId in person.AllParentIds())
                {
                    if (found.TryAdd(parentId, above))  // an ancestor met before was nearer
                    {
                        next.Add(parentId);
                    }
                }
            }

            level = next;
        }

        return found;
    }

    /// <summary>The nearest ancestor shared by two people, in generations (see the file header).</summary>
    /// <param name="first">One person's ancestors, from AncestorsOf.</param>
    /// <param name="second">The other person's ancestors, from AncestorsOf.</param>
    /// <returns>1 for brother and sister, 2 for first cousins...; null when no shared ancestor is in the two lists.</returns>
    public static int? SharedAncestor(IReadOnlyDictionary<string, int> first, IReadOnlyDictionary<string, int> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        int? nearest = null;
        foreach (KeyValuePair<string, int> ancestor in first)
        {
            if (second.TryGetValue(ancestor.Key, out int above))
            {
                int generations = Math.Max(ancestor.Value, above);
                nearest = nearest == null ? generations : Math.Min(nearest.Value, generations);
            }
        }

        return nearest;
    }

    /// <summary>
    /// The shortest way through the family tree from one person to another: up
    /// to an ancestor they share, then down.
    /// Example: from a king to his brother's son, 1 up and 2 down.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="from">The person the way starts at.</param>
    /// <param name="to">The person it leads to (they may be new, but their parents must be in the book).</param>
    /// <returns>The steps up, then down; null when they share no ancestor. (0, 1) is a child, (1, 0) a parent.</returns>
    public static (int Up, int Down)? NearestWay(CharacterBook book, Character from, Character to)
    {
        Dictionary<string, int> aboveFrom = AncestorsOf(book, from, int.MaxValue);
        (int Up, int Down)? nearest = null;
        foreach ((string id, int down) in AncestorsOf(book, to, int.MaxValue))
        {
            if (aboveFrom.TryGetValue(id, out int up) && (nearest == null || up + down < nearest.Value.Up + nearest.Value.Down))
            {
                nearest = (up, down);
            }
        }

        return nearest;
    }

    /// <summary>
    /// True when two people share an ancestor at most so many generations
    /// back. Quicker than SharedAncestor, because it stops at the first one found.
    /// </summary>
    /// <param name="first">One person's ancestors, from AncestorsOf.</param>
    /// <param name="second">The other person's ancestors, from AncestorsOf.</param>
    /// <param name="generations">The most generations back that count (2 = first cousins and closer).</param>
    /// <returns>True when they are that closely related.</returns>
    public static bool AreRelated(IReadOnlyDictionary<string, int> first, IReadOnlyDictionary<string, int> second, int generations)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        foreach (KeyValuePair<string, int> ancestor in first)
        {
            if (ancestor.Value <= generations && second.TryGetValue(ancestor.Key, out int above) && above <= generations)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when one person is a forebear, a brother or sister, or an uncle or
    /// aunt (great-uncles included) of the other: they share an ancestor who is
    /// one of the two people or a parent of one of them.
    /// </summary>
    /// <param name="first">One person's ancestors, from AncestorsOf (all generations).</param>
    /// <param name="second">The other person's ancestors, from AncestorsOf (all generations).</param>
    /// <returns>True when they are such close kin; false for cousins.</returns>
    public static bool AreCloseKin(IReadOnlyDictionary<string, int> first, IReadOnlyDictionary<string, int> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        foreach (KeyValuePair<string, int> ancestor in first)
        {
            if (second.TryGetValue(ancestor.Key, out int above) && Math.Min(ancestor.Value, above) <= 1)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The shared ancestor in words, for lists. Example: 2 gives "share a grandparent".</summary>
    /// <param name="generations">The count given by SharedAncestor (1 or more).</param>
    /// <returns>The words.</returns>
    public static string InWords(int generations)
    {
        switch (generations)
        {
            case 1:
                return "share a parent";
            case 2:
                return "share a grandparent";
            case 3:
                return "share a great-grandparent";
            default:
                return "share an ancestor " + generations.ToString(System.Globalization.CultureInfo.InvariantCulture) + " generations back";
        }
    }
}
