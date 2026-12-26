// LineageRules.cs
//
// WHAT: the rules the lineages of a book must follow (format 1.14):
//   1. every lineage ID is unique;
//   2. an older lineage named (first or second parent) must exist;
//   3. a lineage is not its own parent, its two parents are different,
//      and a second parent is only set together with a first one;
//   4. NO LINEAGE COMES FROM ITSELF, even through others (no circle:
//      Valois branch of Capet, Capet branch of Valois);
//   5. a character's lineage must exist.
// Called by CharacterRules.FindProblems, so the book's constructor (every
// change) and the file reader (subset 2.1) use the very same rules.
//
// HOW RULE 4 IS CHECKED: the same three-colour depth-first search as the
// characters' "nobody is their own ancestor" rule (CharacterRules.cs,
// Cormen et al., "Introduction to Algorithms", section 22.3), walking up
// through the older lineages, with an explicit stack.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the lineages (see the file header).</summary>
public static class LineageRules
{
    /// <summary>Adds a plain sentence for every lineage rule broken.</summary>
    /// <param name="characters">The characters (rule 5).</param>
    /// <param name="lineages">The lineages.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<Character> characters, IReadOnlyList<Lineage> lineages, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(lineages);
        ArgumentNullException.ThrowIfNull(problems);
        Dictionary<string, Lineage> byId = new Dictionary<string, Lineage>(StringComparer.Ordinal);
        foreach (Lineage lineage in lineages)
        {
            if (!byId.TryAdd(lineage.Id, lineage))
            {
                problems.Add("Two dynasties have the same ID '" + lineage.Id + "'.");
            }
        }

        int before = problems.Count;
        foreach (Lineage lineage in lineages)
        {
            CheckParents(lineage, byId, problems);
        }

        foreach (Character character in characters)
        {
            if (character.LineageId != null && !byId.ContainsKey(character.LineageId))
            {
                problems.Add("Character '" + character.ShownName + "' belongs to a dynasty '" + character.LineageId + "' that does not exist.");
            }
        }

        if (problems.Count == before)
        {
            string? circle = FindCircle(lineages, byId);
            if (circle != null)
            {
                problems.Add(circle);
            }
        }
    }

    // Rules 2 and 3 for one lineage.
    private static void CheckParents(Lineage lineage, Dictionary<string, Lineage> byId, List<string> problems)
    {
        string what = "Dynasty '" + lineage.ShownName + "'";
        if (lineage.FirstParentId == null && lineage.SecondParentId != null)
        {
            problems.Add(what + " has a second parent dynasty but no first one.");
        }

        if (lineage.FirstParentId != null && lineage.FirstParentId == lineage.SecondParentId)
        {
            problems.Add(what + " names the same parent dynasty twice.");
        }

        foreach (string parentId in lineage.ParentIds())
        {
            if (parentId == lineage.Id)
            {
                problems.Add(what + " cannot come from itself.");
            }
            else if (!byId.ContainsKey(parentId))
            {
                problems.Add(what + " names a parent dynasty '" + parentId + "' that does not exist.");
            }
        }
    }

    // Rule 4 (see the file header). Returns the problem, or null when there is no circle.
    private static string? FindCircle(IReadOnlyList<Lineage> lineages, Dictionary<string, Lineage> byId)
    {
        // 0 or missing = not visited yet (white), 1 = being visited (grey), 2 = done (black).
        Dictionary<string, int> colour = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Lineage start in lineages)
        {
            if (colour.ContainsKey(start.Id))
            {
                continue;
            }

            // Each stack entry: a lineage and how many of its parents were already walked.
            Stack<(Lineage Lineage, int NextParent)> stack = new Stack<(Lineage, int)>();
            stack.Push((start, 0));
            colour[start.Id] = 1;
            while (stack.Count > 0)
            {
                (Lineage lineage, int next) = stack.Pop();
                List<string> parents = lineage.ParentIds();
                if (next >= parents.Count)
                {
                    colour[lineage.Id] = 2;
                    continue;
                }

                stack.Push((lineage, next + 1));
                Lineage parent = byId[parents[next]];
                colour.TryGetValue(parent.Id, out int parentColour);
                if (parentColour == 1)
                {
                    return "Dynasty '" + parent.ShownName + "' would come from itself.";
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
