// DirectRelatives.cs
//
// WHAT: the direct relatives of a person, each with the kind of tie:
// parents, adoptive parents, husbands and wives, the other parent of a
// child (married or not), children, brothers and sisters.
//
// WHY THE OTHER PARENT OF A CHILD: without them, opening a man with a child
// out of wedlock would show the child but not say whose it also is.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>How a relative is tied to a person.</summary>
public enum RelativeKind
{
    /// <summary>A husband, a wife, or the other parent of a child.</summary>
    Partner,

    /// <summary>A child, by birth or adopted.</summary>
    Child,

    /// <summary>The father or the mother.</summary>
    Parent,

    /// <summary>An adoptive parent.</summary>
    AdoptiveParent,

    /// <summary>A brother or a sister (half ones included).</summary>
    Sibling,
}

/// <summary>Lists the direct relatives of a person (see the file header).</summary>
public static class DirectRelatives
{
    /// <summary>The direct relatives of a person, each once, in the order of RelativeKind.</summary>
    /// <param name="book">All characters and marriages.</param>
    /// <param name="characterId">The person.</param>
    /// <returns>A new list; empty for someone alone or unknown.</returns>
    public static List<(string Id, RelativeKind Kind)> Of(CharacterBook book, string characterId)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<(string Id, RelativeKind Kind)> found = new List<(string Id, RelativeKind Kind)>();
        Character? person = book.Find(characterId);
        if (person == null)
        {
            return found;
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { characterId };
        void Add(string? id, RelativeKind kind)
        {
            if (id != null && book.Find(id) != null && seen.Add(id))
            {
                found.Add((id, kind));
            }
        }

        // Parents and children are noted first, so that a person who is both
        // (a son who also has a child with his mother, for example) is taken as a
        // parent or a child, from both sides; the order of the list is made by the sort at the end.
        Add(person.FatherId, RelativeKind.Parent);
        Add(person.MotherId, RelativeKind.Parent);
        List<Character> birthChildren = book.ChildrenOf(characterId, false);
        foreach (Character child in birthChildren)
        {
            Add(child.Id, RelativeKind.Child);
        }

        foreach (Character child in book.ChildrenOf(characterId, true))
        {
            Add(child.Id, RelativeKind.Child);
        }

        foreach (Marriage marriage in book.MarriagesOf(characterId))
        {
            Add(marriage.OtherThan(characterId), RelativeKind.Partner);
        }

        foreach (Character child in birthChildren)
        {
            Add(child.FatherId, RelativeKind.Partner);
            Add(child.MotherId, RelativeKind.Partner);
        }

        foreach (string adoptiveId in person.AdoptiveParentIds)
        {
            Add(adoptiveId, RelativeKind.AdoptiveParent);
        }

        foreach (Character sibling in book.SiblingsOf(characterId))
        {
            Add(sibling.Id, RelativeKind.Sibling);
        }

        List<(string Id, RelativeKind Kind)> ordered = new List<(string Id, RelativeKind Kind)>();
        foreach (RelativeKind kind in Enum.GetValues<RelativeKind>())
        {
            ordered.AddRange(found.FindAll(relative => relative.Kind == kind));
        }

        return ordered;
    }
}
