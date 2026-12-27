// DynastyFollowers.cs
//
// WHAT: who changes dynasty when one person joins one: the person, and their
// descendants at any depth (children by birth and adopted children).
//
// WHICH DESCENDANTS FOLLOW (DescendantsChoice):
//   - Follow (the usual choice): those who have no dynasty, and those who are
//     in the dynasty the person leaves. A descendant in ANOTHER dynasty stays
//     there, and so do the people who descend from the person only through them.
//   - FollowFromAnyDynasty: all of them, whatever their dynasty.
//   - Stay: none of them; the person joins alone.
//
// WHY THE USUAL CHOICE STOPS AT ANOTHER DYNASTY: when a princess joins the
// Karlings, her sons, kings of the house of Capet, would otherwise all become
// Karlings, and the map would lose a dynasty by a single click.
//
// THE SONS' AND DAUGHTERS' CHILDREN are treated alike: the rule of newborns
// (LineageRule) is not asked. Example: Hugh joins Capet. His daughter Anna
// and her son Odo have no dynasty: both follow, also when Capet passes
// through fathers only.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>What the descendants do when a person joins a dynasty (see the header of DynastyFollowers.cs).</summary>
public enum DescendantsChoice
{
    /// <summary>They follow, except those who belong to another dynasty.</summary>
    Follow,

    /// <summary>All of them follow, also those who belong to another dynasty.</summary>
    FollowFromAnyDynasty,

    /// <summary>They keep the dynasty they have, or none.</summary>
    Stay,
}

/// <summary>Finds who follows a person into a dynasty (see the file header).</summary>
public static class DynastyFollowers
{
    /// <summary>The person and the descendants who go with them into a dynasty.</summary>
    /// <param name="book">The characters, before the change.</param>
    /// <param name="characterId">The person who joins.</param>
    /// <param name="newLineageId">The dynasty joined, or null when it does not exist yet. Its members are part of the result, and their children are looked at too.</param>
    /// <param name="choice">Which descendants follow.</param>
    /// <returns>The IDs, the person first, then generation after generation; each person once. Empty when there is no such person.</returns>
    public static List<string> Of(CharacterBook book, string characterId, string? newLineageId, DescendantsChoice choice)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<string> found = new List<string>();
        Character? person = book.Find(characterId);
        if (person == null)
        {
            return found;
        }

        found.Add(characterId);
        if (choice == DescendantsChoice.Stay)
        {
            return found;
        }

        // "found" grows during the walk: each person added is visited in their
        // turn and asked for their children. "seen" is the same people, only
        // faster to search; it also stops someone reached by two ways (the
        // child of two cousins) from being added twice.
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { characterId };
        for (int i = 0; i < found.Count; i++)
        {
            List<Character> children = book.ChildrenOf(found[i], false);
            children.AddRange(book.ChildrenOf(found[i], true));
            foreach (Character child in children)
            {
                bool follows = choice == DescendantsChoice.FollowFromAnyDynasty
                    || child.LineageId == null
                    || child.LineageId == person.LineageId
                    || child.LineageId == newLineageId;
                if (follows && seen.Add(child.Id))
                {
                    found.Add(child.Id);
                }
            }
        }

        return found;
    }
}
