// CharacterBookMerge.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): puts
// two books together, for "Import characters and states" (the project
// owner's characters-and-states spec, section 6): every character,
// marriage, lineage, function, holding, attribute, state value, relation,
// league and flag of the other book is added after this book's own.
//
// WHY NOTHING IS MATCHED: the spec's rule for conflicts is "keep both
// copies" (inferred). The imported book has new IDs of its own (given by
// the storage set when the file is read), so nothing in it can clash with
// this book: a "Robert" imported twice is two characters, which the user
// may remove. The new book is built with the usual constructor, so it is
// checked by every rule, exactly like a book read from a file.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>Putting two books together (see the file header).</summary>
public sealed partial class CharacterBook
{
    /// <summary>
    /// A book with everything of this book, then everything of another one.
    /// Example: <c>book.WithAllOf(imported)</c>.
    /// </summary>
    /// <param name="other">The other book, whose IDs must differ from this book's.</param>
    /// <returns>The new book (this same book when the other one is empty).</returns>
    /// <exception cref="ArgumentException">When an ID is in both books, or another rule is broken.</exception>
    public CharacterBook WithAllOf(CharacterBook other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (other.IsEmpty)
        {
            return this;
        }

        return new CharacterBook(
            Joined(characters, other.characters),
            Joined(marriages, other.marriages),
            Joined(lineages, other.lineages),
            Joined(functions, other.functions),
            Joined(holdings, other.holdings),
            Joined(characterAttributes, other.characterAttributes),
            Joined(stateAttributes, other.stateAttributes),
            Joined(stateValues, other.stateValues),
            Joined(relationKinds, other.relationKinds),
            Joined(relations, other.relations),
            Joined(leagues, other.leagues),
            Joined(flags, other.flags),
            Joined(claims, other.claims));
    }

    // One list after the other, in a new list.
    private static List<T> Joined<T>(IReadOnlyList<T> first, IReadOnlyList<T> second)
    {
        List<T> all = new List<T>(first);
        all.AddRange(second);
        return all;
    }
}
