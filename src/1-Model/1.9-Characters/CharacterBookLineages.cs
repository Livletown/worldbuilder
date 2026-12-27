// CharacterBookLineages.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// lineages (dynasties and houses, format 1.14, spec 1.4).
//   - questions: FindLineage, MembersOf (the characters in a lineage),
//     BranchesOf (the younger lineages that come from it);
//   - changes, each giving a NEW book: WithLineage (add), WithLineageChanged,
//     WithoutLineage (remove), WithFounded ("found a new lineage from these
//     two": a new lineage and the characters who move into it, at once).
//
// WHAT REMOVING A LINEAGE DOES: its members belong to no lineage any more,
// and the younger lineages that came from it forget it (a house of two
// lineages keeps the other one). Undo brings everything back, since the
// old book is kept whole.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The lineages part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    // Built the first time it is needed, like the family indexes (CharacterBook.cs).
    private Dictionary<string, List<Character>>? membersByLineage;

    /// <summary>Finds a lineage by ID.</summary>
    /// <param name="id">The lineage's ID (null gives null).</param>
    /// <returns>The lineage, or null when there is none with this ID.</returns>
    public Lineage? FindLineage(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return lineagesById.TryGetValue(id, out Lineage? found) ? found : null;
    }

    /// <summary>The characters who belong to a lineage, oldest first (unknown births last).</summary>
    /// <param name="lineageId">The lineage's ID.</param>
    /// <returns>A new list (empty when there is no member or no such lineage).</returns>
    public List<Character> MembersOf(string lineageId)
    {
        if (membersByLineage == null)
        {
            Dictionary<string, List<Character>> index = new Dictionary<string, List<Character>>(StringComparer.Ordinal);
            foreach (Character character in characters)
            {
                if (character.LineageId == null)
                {
                    continue;
                }

                if (!index.TryGetValue(character.LineageId, out List<Character>? list))
                {
                    list = new List<Character>();
                    index.Add(character.LineageId, list);
                }

                list.Add(character);
            }

            foreach (List<Character> list in index.Values)
            {
                list.Sort(CompareByBirth);
            }

            membersByLineage = index;
        }

        return membersByLineage.TryGetValue(lineageId, out List<Character>? found) ? new List<Character>(found) : new List<Character>();
    }

    /// <summary>The younger lineages that come from this one (as first or second parent), in the book's order.</summary>
    /// <param name="lineageId">The older lineage's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public List<Lineage> BranchesOf(string lineageId)
    {
        // A plain walk: lineages are counted in tens or hundreds, not thousands.
        return lineages.FindAll(lineage => lineage.FirstParentId == lineageId || lineage.SecondParentId == lineageId);
    }

    /// <summary>A copy with one more lineage.</summary>
    /// <param name="lineage">The new lineage (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule (LineageRules).</exception>
    public CharacterBook WithLineage(Lineage lineage)
    {
        ArgumentNullException.ThrowIfNull(lineage);
        List<Lineage> list = new List<Lineage>(lineages) { lineage };
        return Copy(characters, marriages, list, functions, holdings);
    }

    /// <summary>A copy where one lineage is replaced by a changed version (same ID).</summary>
    /// <param name="lineage">The changed lineage.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no lineage has this ID, or the result would break a rule.</exception>
    public CharacterBook WithLineageChanged(Lineage lineage)
    {
        ArgumentNullException.ThrowIfNull(lineage);
        int index = lineages.FindIndex(known => known.Id == lineage.Id);
        if (index < 0)
        {
            throw new ArgumentException("No dynasty has the ID '" + lineage.Id + "'.", nameof(lineage));
        }

        List<Lineage> list = new List<Lineage>(lineages);
        list[index] = lineage;
        return Copy(characters, marriages, list, functions, holdings);
    }

    /// <summary>A copy without one lineage (see the file header for what happens to its members and branches).</summary>
    /// <param name="lineageId">The lineage's ID.</param>
    /// <returns>The new book (this book when there is no such lineage).</returns>
    public CharacterBook WithoutLineage(string lineageId)
    {
        return WithoutLineages(new HashSet<string>(StringComparer.Ordinal) { lineageId });
    }

    /// <summary>A copy without some lineages, in one pass (hundreds can be removed at once).</summary>
    /// <param name="lineageIds">The lineages' IDs.</param>
    /// <returns>The new book (this book when none of them exists).</returns>
    public CharacterBook WithoutLineages(IReadOnlySet<string> lineageIds)
    {
        ArgumentNullException.ThrowIfNull(lineageIds);
        if (!lineages.Exists(lineage => lineageIds.Contains(lineage.Id)))
        {
            return this;
        }

        List<Character> people = new List<Character>(characters.Count);
        foreach (Character character in characters)
        {
            bool loses = character.LineageId != null && lineageIds.Contains(character.LineageId);
            people.Add(loses ? character with { LineageId = null } : character);
        }

        List<Lineage> kept = new List<Lineage>();
        foreach (Lineage lineage in lineages)
        {
            if (!lineageIds.Contains(lineage.Id))
            {
                kept.Add(WithoutParentLineages(lineage, lineageIds));
            }
        }

        return Copy(people, marriages, kept, functions, holdings);
    }

    /// <summary>
    /// "Found a new lineage from these two" (spec 1.4): a copy with a new
    /// lineage (whose older lineages are set on it) and the given characters
    /// moved into it, all at once.
    /// </summary>
    /// <param name="lineage">The new lineage (its ID must be new).</param>
    /// <param name="memberIds">The characters who move into it (each must exist; may be empty).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When a character does not exist, or the result would break a rule.</exception>
    public CharacterBook WithFounded(Lineage lineage, IEnumerable<string> memberIds)
    {
        ArgumentNullException.ThrowIfNull(lineage);
        ArgumentNullException.ThrowIfNull(memberIds);
        List<Lineage> list = new List<Lineage>(lineages) { lineage };
        return Copy(PeopleMovedInto(lineage.Id, memberIds), marriages, list, functions, holdings);
    }

    /// <summary>A copy where the given characters belong to a lineage, all at once. Example: <c>book.WithMembers("ln-capet", new[] { "ch-1", "ch-2" })</c>.</summary>
    /// <param name="lineageId">The lineage they join (it must exist).</param>
    /// <param name="memberIds">The characters (each must exist).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When a character or the lineage does not exist.</exception>
    public CharacterBook WithMembers(string lineageId, IEnumerable<string> memberIds)
    {
        ArgumentException.ThrowIfNullOrEmpty(lineageId);
        ArgumentNullException.ThrowIfNull(memberIds);
        return Copy(PeopleMovedInto(lineageId, memberIds), marriages, lineages, functions, holdings);
    }

    // Everyone, in the same order, where the given characters belong to the lineage.
    private List<Character> PeopleMovedInto(string lineageId, IEnumerable<string> memberIds)
    {
        HashSet<string> moving = new HashSet<string>(memberIds, StringComparer.Ordinal);
        foreach (string id in moving)
        {
            if (Find(id) == null)
            {
                throw new ArgumentException("No character has the ID '" + id + "'.", nameof(memberIds));
            }
        }

        List<Character> people = new List<Character>(characters.Count);
        foreach (Character character in characters)
        {
            people.Add(moving.Contains(character.Id) ? character with { LineageId = lineageId } : character);
        }

        return people;
    }

    // The same lineage without the given older lineage; a second parent
    // left alone moves up to first (LineageRules wants the first one set).
    private static Lineage WithoutParentLineages(Lineage lineage, IReadOnlySet<string> removedIds)
    {
        List<string> parents = lineage.ParentIds();
        if (parents.RemoveAll(removedIds.Contains) == 0)
        {
            return lineage;
        }

        return lineage with
        {
            FirstParentId = parents.Count > 0 ? parents[0] : null,
            SecondParentId = parents.Count > 1 ? parents[1] : null,
        };
    }
}
