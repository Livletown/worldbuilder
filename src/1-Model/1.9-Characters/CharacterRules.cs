// CharacterRules.cs
//
// WHAT: the rules a book of characters must follow, written in one place:
//   1. every ID is unique (characters and marriages);
//   2. a father, mother, adoptive parent or spouse named must exist;
//   3. nobody is their own parent, and the father is not the mother;
//   4. an adoptive parent is listed once, and is not also the father or mother;
//   5. NOBODY IS THEIR OWN ANCESTOR (no circle of parents: A child of B child of A);
//   6. a death does not come before the birth, a divorce not before the marriage
//      (only checked when both numbers are known);
//   7. a marriage joins two different people.
// The lineages' rules (format 1.14) are in LineageRules.cs; FindProblems
// checks both, so one call says whether a whole book is sound.
// Sex is NOT checked (a "mother" may have no sex given): rough data must work
// (spec 1.2), and the author may have reasons we do not know.
//
// WHY ONE PLACE: the book's constructor (every change) and the file reader
// (subset 2.1, a file edited by hand) use the very same rules, so a book
// the app accepts is always one it can save and open again.
//
// HOW RULE 5 IS CHECKED: a "depth-first search" with three colours, the
// textbook way to find a cycle in a directed graph (Cormen et al.,
// "Introduction to Algorithms", section 22.3): a person being visited is
// "grey"; meeting a grey person again while walking up through parents means
// we went round in a circle. Written with an explicit stack, not
// recursion, so a family of thousands of generations cannot overflow it.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of a book of characters (see the file header).</summary>
public static class CharacterRules
{
    /// <summary>Finds every rule broken by these characters, marriages and lineages.</summary>
    /// <param name="characters">The characters.</param>
    /// <param name="marriages">The marriages.</param>
    /// <param name="lineages">The lineages (LineageRules.cs).</param>
    /// <returns>One plain sentence per problem; empty when all is well.</returns>
    public static List<string> FindProblems(IReadOnlyList<Character> characters, IReadOnlyList<Marriage> marriages, IReadOnlyList<Lineage> lineages)
    {
        ArgumentNullException.ThrowIfNull(lineages);
        List<string> problems = FindProblems(characters, marriages);
        LineageRules.AddProblems(characters, lineages, problems);
        return problems;
    }

    /// <summary>
    /// Finds every rule broken by these characters and marriages, leaving
    /// out the lineages' rules (the file reader names those apart).
    /// </summary>
    /// <param name="characters">The characters.</param>
    /// <param name="marriages">The marriages.</param>
    /// <returns>One plain sentence per problem; empty when all is well.</returns>
    public static List<string> FindProblems(IReadOnlyList<Character> characters, IReadOnlyList<Marriage> marriages)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(marriages);
        List<string> problems = new List<string>();
        Dictionary<string, Character> byId = new Dictionary<string, Character>(StringComparer.Ordinal);
        foreach (Character character in characters)
        {
            if (!byId.TryAdd(character.Id, character))
            {
                problems.Add("Two characters have the same ID '" + character.Id + "'.");
            }
        }

        foreach (Character character in characters)
        {
            CheckParents(character, byId, problems);
            CheckOrder(character.Birth, character.Death, "Character '" + character.ShownName + "' dies before being born.", problems);
        }

        CheckMarriages(marriages, byId, problems);
        if (problems.Count == 0)
        {
            string? circle = FindCircle(characters, byId);
            if (circle != null)
            {
                problems.Add(circle);
            }
        }

        return problems;
    }

    // Rules 2, 3 and 4 for one character.
    private static void CheckParents(Character character, Dictionary<string, Character> byId, List<string> problems)
    {
        string who = "Character '" + character.ShownName + "'";
        foreach (string parentId in character.AllParentIds())
        {
            if (parentId == character.Id)
            {
                problems.Add(who + " cannot be their own parent.");
            }
            else if (!byId.ContainsKey(parentId))
            {
                problems.Add(who + " names a parent '" + parentId + "' who does not exist.");
            }
        }

        if (character.FatherId != null && character.FatherId == character.MotherId)
        {
            problems.Add(who + " has the same person as father and mother.");
        }

        HashSet<string> adoptive = new HashSet<string>(StringComparer.Ordinal);
        foreach (string parentId in character.AdoptiveParentIds)
        {
            if (!adoptive.Add(parentId))
            {
                problems.Add(who + " has the same adoptive parent twice.");
            }
            else if (parentId == character.FatherId || parentId == character.MotherId)
            {
                problems.Add(who + " has their father or mother also as an adoptive parent.");
            }
        }
    }

    // Rules 1 (marriage IDs), 2 (spouses exist), 6 (divorce after marriage) and 7.
    private static void CheckMarriages(IReadOnlyList<Marriage> marriages, Dictionary<string, Character> byId, List<string> problems)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Marriage marriage in marriages)
        {
            if (!ids.Add(marriage.Id))
            {
                problems.Add("Two marriages have the same ID '" + marriage.Id + "'.");
            }

            if (marriage.FirstId == marriage.SecondId)
            {
                problems.Add("A marriage joins '" + marriage.FirstId + "' to themselves.");
            }

            foreach (string spouseId in new[] { marriage.FirstId, marriage.SecondId })
            {
                if (!byId.ContainsKey(spouseId))
                {
                    problems.Add("A marriage names a spouse '" + spouseId + "' who does not exist.");
                }
            }

            CheckOrder(marriage.Married, marriage.Divorced, "A marriage ends in divorce before it begins.", problems);
        }
    }

    // Rule 6: when both numbers are known, the second must not come first.
    private static void CheckOrder(CharacterDate first, CharacterDate second, string problem, List<string> problems)
    {
        if (first.Number != null && second.Number != null && second.Number.Value < first.Number.Value)
        {
            problems.Add(problem);
        }
    }

    // Rule 5 (see the file header). Returns the problem, or null when there is no circle.
    private static string? FindCircle(IReadOnlyList<Character> characters, Dictionary<string, Character> byId)
    {
        // 0 or missing = not visited yet (white), 1 = being visited (grey), 2 = done (black).
        Dictionary<string, int> colour = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Character start in characters)
        {
            if (colour.ContainsKey(start.Id))
            {
                continue;
            }

            // Each stack entry: a person and how many of their parents were already walked.
            Stack<(Character Person, int NextParent)> stack = new Stack<(Character, int)>();
            stack.Push((start, 0));
            colour[start.Id] = 1;
            while (stack.Count > 0)
            {
                (Character person, int next) = stack.Pop();
                List<string> parents = person.AllParentIds();
                if (next >= parents.Count)
                {
                    colour[person.Id] = 2;
                    continue;
                }

                stack.Push((person, next + 1));
                Character parent = byId[parents[next]];
                colour.TryGetValue(parent.Id, out int parentColour);
                if (parentColour == 1)
                {
                    return "Character '" + parent.ShownName + "' would be their own ancestor.";
                }

                if (parentColour == 0)
                {
                    colour[parent.Id] = 1;
                    stack.Push((parent, 0));
                }
            }
        }

        return null;
    }
}
