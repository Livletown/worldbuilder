// FamilyMembers.cs (subset 1.9 Characters)
//
// WHAT: which people make up a family, for the Characters window's filter
// and its "Select family" button:
//   - DescendantsAndSpouses: one person, all their descendants (birth and
//     adopted), and the husbands and wives who only belong to this family;
//   - WithOwnSpouses: any set of people, plus those same husbands and wives.
//
// WHICH SPOUSES ARE TAKEN: a spouse counts only when they have no relatives
// elsewhere: no parent is known, and every child and every other husband or
// wife of theirs is already in the set. WHY: the lineage generator makes spouses exactly like that, so a
// family made by mistake is found whole; but a princess of another dynasty
// who married into the family has parents (or other children) of her own,
// and removing the family must not take her away too.
//
// A LIMIT: someone without known parents, children or another marriage, but
// with a lineage of their own (the childless founder of another house), IS
// taken: the generator can also give its spouses a lineage, so nothing tells
// the two apart. The Characters window lists each name with its lineage.
//
// WHY NOT ONLY THE LINEAGE: a generated family may have no lineage at all,
// and its spouses (or some grandchildren) may belong to another one.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>Finds the people of a family (see the file header).</summary>
public static class FamilyMembers
{
    /// <summary>
    /// One person, all their descendants, and the spouses with no relatives elsewhere.
    /// Example: for an ancestor given descendants by "Generate descendants...", everyone the generator made.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="characterId">The person the family comes from.</param>
    /// <returns>The IDs (a new set; empty when there is no such person).</returns>
    public static HashSet<string> DescendantsAndSpouses(CharacterBook book, string characterId)
    {
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> family = new HashSet<string>(StringComparer.Ordinal);
        if (book.Find(characterId) == null)
        {
            return family;
        }

        // Generation after generation: each person found is asked for their children.
        Queue<string> toVisit = new Queue<string>();
        family.Add(characterId);
        toVisit.Enqueue(characterId);
        while (toVisit.Count > 0)
        {
            string parentId = toVisit.Dequeue();
            List<Character> children = book.ChildrenOf(parentId, false);
            children.AddRange(book.ChildrenOf(parentId, true));
            foreach (Character child in children)
            {
                if (family.Add(child.Id))
                {
                    toVisit.Enqueue(child.Id);
                }
            }
        }

        return WithOwnSpouses(book, family);
    }

    /// <summary>The same people, plus their husbands and wives who have no relatives elsewhere (see the file header).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="people">The people to start from (their IDs).</param>
    /// <returns>The IDs (a new set).</returns>
    public static HashSet<string> WithOwnSpouses(CharacterBook book, IReadOnlySet<string> people)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(people);
        HashSet<string> all = new HashSet<string>(people, StringComparer.Ordinal);
        foreach (string id in people)
        {
            foreach (Marriage marriage in book.MarriagesOf(id))
            {
                string spouseId = marriage.OtherThan(id);
                if (!people.Contains(spouseId) && HasNoRelativesOutside(book, spouseId, people))
                {
                    all.Add(spouseId);
                }
            }
        }

        return all;
    }

    // True when the person has no known parent, and no child, husband or wife outside the given people.
    private static bool HasNoRelativesOutside(CharacterBook book, string characterId, IReadOnlySet<string> people)
    {
        Character? person = book.Find(characterId);
        if (person == null || person.AllParentIds().Count > 0)
        {
            return false;
        }

        if (book.MarriagesOf(characterId).Exists(marriage => !people.Contains(marriage.OtherThan(characterId))))
        {
            return false;
        }

        List<Character> children = book.ChildrenOf(characterId, false);
        children.AddRange(book.ChildrenOf(characterId, true));
        return children.TrueForAll(child => people.Contains(child.Id));
    }
}
