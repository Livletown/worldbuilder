// CharacterCopies.cs
//
// WHAT: makes copies of characters or of lineages, for "Copy" and "Paste"
// in their lists (0.58.0), under new IDs. Nothing is added to a book here:
// the commands do it (AddFamilyCommand, subset 1.5).
//
// WHAT A COPY KEEPS (inferred rules, the project owner asked only for "copy, paste"):
//   - every field of the person or lineage, its tags and dated values;
//   - links to others: to the COPY when the other one was copied too, else
//     to the original when it exists in the target map, else none. So a
//     copied family is a family of its own, and one copied brother is
//     still his parents' son;
//   - marriages between two copied people. A marriage with someone who was
//     not copied is not doubled: they would be married twice;
//   - the portrait: its file NAME. The list carries the picture itself to
//     another map (CharacterList.cs, subset 3.3);
//   - functions held are not copied: a throne does not get a second king.
//   - a value of an attribute the target map does not have is left out.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>Copies characters and lineages (see the file header).</summary>
public static class CharacterCopies
{
    /// <summary>Copies some characters, and the marriages between them.</summary>
    /// <param name="source">The book they are in (perhaps another map's).</param>
    /// <param name="ids">Their IDs; those no longer in the book are passed over.</param>
    /// <param name="target">The book the copies are for.</param>
    /// <param name="marriages">The copied marriages.</param>
    /// <param name="newIds">Each copied person's ID, and the ID of the copy.</param>
    /// <returns>The copies.</returns>
    public static List<Character> OfCharacters(CharacterBook source, IEnumerable<string> ids, CharacterBook target,
        out List<Marriage> marriages, out Dictionary<string, string> newIds)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(target);
        newIds = NewIds(ids, id => source.Find(id) != null);
        List<Character> copies = new List<Character>();
        foreach (KeyValuePair<string, string> pair in newIds)
        {
            Character person = source.Find(pair.Key)!;
            List<string> adoptive = new List<string>();
            foreach (string parentId in person.AdoptiveParentIds)
            {
                string? now = LinkTo(parentId, newIds, id => target.Find(id) != null);
                if (now != null)
                {
                    adoptive.Add(now);
                }
            }

            copies.Add(new Character(pair.Value, person.Name)
            {
                Nickname = person.Nickname,
                Sex = person.Sex,
                Birth = person.Birth,
                Death = person.Death,
                FatherId = LinkTo(person.FatherId, newIds, id => target.Find(id) != null),
                MotherId = LinkTo(person.MotherId, newIds, id => target.Find(id) != null),
                AdoptiveParentIds = adoptive,
                OutOfWedlock = person.OutOfWedlock,
                LineageId = target.FindLineage(person.LineageId)?.Id,
                Values = FittingValues(person, target),
                PortraitFileName = person.PortraitFileName,
                Tags = person.Tags,
                Notes = person.Notes,
                Extras = person.Extras,
            });
        }

        marriages = new List<Marriage>();
        foreach (Marriage marriage in source.Marriages)
        {
            if (newIds.TryGetValue(marriage.FirstId, out string? first) && newIds.TryGetValue(marriage.SecondId, out string? second))
            {
                marriages.Add(new Marriage(StableIds.NewIdLike(marriage.Id), first, second)
                {
                    Married = marriage.Married,
                    Divorced = marriage.Divorced,
                    Extras = marriage.Extras,
                });
            }
        }

        return copies;
    }

    /// <summary>Copies some lineages, without their members. A name already taken in the target gets " (copy)".</summary>
    /// <param name="source">The book they are in (perhaps another map's).</param>
    /// <param name="ids">Their IDs; those no longer in the book are passed over.</param>
    /// <param name="target">The book the copies are for.</param>
    /// <param name="newIds">Each copied lineage's ID, and the ID of the copy.</param>
    /// <returns>The copies.</returns>
    public static List<Lineage> OfLineages(CharacterBook source, IEnumerable<string> ids, CharacterBook target, out Dictionary<string, string> newIds)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(target);
        newIds = NewIds(ids, id => source.FindLineage(id) != null);
        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Lineage lineage in target.Lineages)
        {
            taken.Add(lineage.Name);
        }

        List<Lineage> copies = new List<Lineage>();
        foreach (KeyValuePair<string, string> pair in newIds)
        {
            Lineage lineage = source.FindLineage(pair.Key)!;
            string? first = LinkTo(lineage.FirstParentId, newIds, id => target.FindLineage(id) != null);
            string? second = LinkTo(lineage.SecondParentId, newIds, id => target.FindLineage(id) != null);
            copies.Add(new Lineage(pair.Value, CopyName(lineage.Name, taken), lineage.Colour)
            {
                Label = lineage.Label,
                Founded = lineage.Founded,
                FirstParentId = first ?? second,  // the only older lineage is always the first one (Lineage.cs)
                SecondParentId = first == null ? null : second,
                Rule = lineage.Rule,
                NameList = lineage.NameList,
                Tags = lineage.Tags,
                Notes = lineage.Notes,
                Extras = lineage.Extras,
            });
        }

        return copies;
    }

    /// <summary>The name of a copy: the same, or with " (copy)" (then " (copy 2)"...) when it is taken. The name is then taken too.</summary>
    /// <param name="name">The original's name.</param>
    /// <param name="taken">The names in use; the new one is added.</param>
    /// <returns>For example "Valois (copy)"; "" stays "".</returns>
    public static string CopyName(string name, HashSet<string> taken)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(taken);
        string copy = name;
        for (int number = 1; copy.Length > 0 && !taken.Add(copy); number++)
        {
            copy = name + (number == 1 ? " (copy)" : " (copy " + number + ")");
        }

        return copy;
    }

    // A new ID for each known ID, in the order given, each once.
    private static Dictionary<string, string> NewIds(IEnumerable<string> ids, Func<string, bool> isKnown)
    {
        Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string id in ids)
        {
            if (isKnown(id))
            {
                newIds.TryAdd(id, StableIds.NewIdLike(id));
            }
        }

        return newIds;
    }

    // Who a link of a copy leads to (see the file header), or null for nobody.
    private static string? LinkTo(string? id, Dictionary<string, string> newIds, Func<string, bool> isInTarget)
    {
        if (id == null)
        {
            return null;
        }

        if (newIds.TryGetValue(id, out string? copy))
        {
            return copy;
        }

        return isInTarget(id) ? id : null;
    }

    private static List<CharacterValue> FittingValues(Character person, CharacterBook target)
    {
        List<CharacterValue> values = new List<CharacterValue>();
        foreach (CharacterValue value in person.Values)
        {
            AttributeDefinition? attribute = target.FindCharacterAttribute(value.AttributeId);
            if (attribute != null && value.Value.Fits(attribute))
            {
                values.Add(value);
            }
        }

        return values;
    }
}
