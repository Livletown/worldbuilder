// FoundedDynasty.cs
//
// WHAT: a new lineage founded by a character who is already in the book and
// had none, and how several of them are added at once. The founder's
// descendants already in the book follow (DynastyFollowers.cs).
//
// WHY IT IS HERE AND NOT WITH THE GENERATORS (1.10): the generators make
// these dynasties for the preview, and the command of "Keep" (1.5) adds
// them to the map. Both may use 1.9, but 1.5 may not use 1.10.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>A dynasty founded by a character who had none (see the file header).</summary>
/// <param name="FounderId">The founder's ID, someone already in the book.</param>
/// <param name="Lineage">The new lineage.</param>
public sealed record FoundedDynasty(string FounderId, Lineage Lineage)
{
    /// <summary>The characters with these dynasties added and their founders in them, with the founders' descendants.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="founded">The dynasties, whose founders are in the book.</param>
    /// <returns>The new book.</returns>
    public static CharacterBook AddTo(CharacterBook book, IReadOnlyList<FoundedDynasty> founded)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(founded);
        List<Lineage> lineages = new List<Lineage>();
        foreach (FoundedDynasty dynasty in founded)
        {
            lineages.Add(dynasty.Lineage);
        }

        CharacterBook changed = lineages.Count == 0 ? book : book.WithMany(new List<Character>(), new List<Marriage>(), lineages);
        foreach (FoundedDynasty dynasty in founded)
        {
            if (changed.Find(dynasty.FounderId) == null)
            {
                throw new ArgumentException("An ancestor is no longer in the map.", nameof(founded));
            }

            List<string> members = DynastyFollowers.Of(changed, dynasty.FounderId, dynasty.Lineage.Id, DescendantsChoice.Follow);
            changed = changed.WithMembers(dynasty.Lineage.Id, members);
        }

        return changed;
    }
}
