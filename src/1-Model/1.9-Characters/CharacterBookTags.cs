// CharacterBookTags.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the tags
// of characters and lineages (format 1.30): which tags are in use, and
// giving a tag to (or taking it from) many objects at once.
//
// WHY AT ONCE: changing 500 people one by one would check the whole book
// 500 times; here it is copied and checked once.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>Tags of characters and lineages (see the file header).</summary>
public sealed partial class CharacterBook
{
    /// <summary>A copy where some characters and lineages have a tag, or no longer have it.</summary>
    /// <param name="ids">The IDs of the characters and lineages; unknown ones are passed over.</param>
    /// <param name="tag">The tag (capitals ignored).</param>
    /// <param name="has">True to give it, false to take it away.</param>
    /// <returns>The new book, or this one when nothing changes.</returns>
    public CharacterBook WithTag(IReadOnlySet<string> ids, string tag, bool has)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(tag);
        bool any = false;
        List<Character> people = new List<Character>(characters.Count);
        foreach (Character person in characters)
        {
            IReadOnlyList<string> tags = ids.Contains(person.Id) ? TagList.WithTag(person.Tags, tag, has) : person.Tags;
            bool changes = !ReferenceEquals(tags, person.Tags);
            people.Add(changes ? person with { Tags = tags } : person);
            any = any || changes;
        }

        List<Lineage> houses = new List<Lineage>(lineages.Count);
        foreach (Lineage lineage in lineages)
        {
            IReadOnlyList<string> tags = ids.Contains(lineage.Id) ? TagList.WithTag(lineage.Tags, tag, has) : lineage.Tags;
            bool changes = !ReferenceEquals(tags, lineage.Tags);
            houses.Add(changes ? lineage with { Tags = tags } : lineage);
            any = any || changes;
        }

        return any ? Copy(people, marriages, houses, functions, holdings) : this;
    }
}
