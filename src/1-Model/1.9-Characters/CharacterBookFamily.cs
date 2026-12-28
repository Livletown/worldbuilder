// CharacterBookFamily.cs
//
// WHAT: the other part of the CharacterBook class ("partial class": one
// class written in several files): the family questions. Who are this
// person's children (birth or adopted), brothers and sisters, marriages?
// Answers come sorted by birth (or marriage) number, unknown last, and
// people with the same number keep the book's order. Also the changes of
// marriages (WithMarriage, WithMarriageChanged, WithoutMarriage).
//
// WHY THE INDEXES ARE BUILT LATE: see CharacterBook.cs.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The family questions of a book of characters (see the file header).</summary>
public sealed partial class CharacterBook
{
    /// <summary>
    /// The children of a character: those whose father or mother they are
    /// (adoptive = false), or those they adopted (adoptive = true). Sorted by
    /// birth number (unknown births last), then in the book's order.
    /// </summary>
    /// <param name="parentId">The parent's ID.</param>
    /// <param name="adoptive">False for birth children, true for adopted children.</param>
    /// <returns>A new list, empty when there is none.</returns>
    public List<Character> ChildrenOf(string parentId, bool adoptive)
    {
        childrenByParent ??= BuildChildrenIndex();
        List<Character> found = new List<Character>();
        if (childrenByParent.TryGetValue(parentId, out List<Character>? children))
        {
            foreach (Character child in children)
            {
                bool isBirthChild = child.FatherId == parentId || child.MotherId == parentId;
                if (isBirthChild != adoptive)
                {
                    found.Add(child);
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Brothers and sisters: other characters sharing the father or the
    /// mother (half-siblings included), sorted like children.
    /// </summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>A new list, empty when there is none (or the character is unknown).</returns>
    public List<Character> SiblingsOf(string characterId)
    {
        List<Character> siblings = new List<Character>();
        Character? character = Find(characterId);
        if (character == null)
        {
            return siblings;
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { characterId };
        foreach (string? parentId in new[] { character.FatherId, character.MotherId })
        {
            if (parentId == null)
            {
                continue;
            }

            foreach (Character sibling in ChildrenOf(parentId, false))
            {
                if (seen.Add(sibling.Id))
                {
                    InsertByBirth(siblings, sibling);
                }
            }
        }

        return siblings;
    }

    /// <summary>The marriages of a character, sorted by marriage number (unknown last), then in the book's order.</summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>A new list, empty when there is none.</returns>
    public List<Marriage> MarriagesOf(string characterId)
    {
        marriagesByCharacter ??= BuildMarriageIndex();
        return marriagesByCharacter.TryGetValue(characterId, out List<Marriage>? found)
            ? new List<Marriage>(found)
            : new List<Marriage>();
    }

    /// <summary>
    /// Compares two characters by birth number (unknown births last); used to
    /// sort children and siblings. Characters with the same birth keep their order
    /// only when the caller sorts with a stable method (see ChildrenOf).
    /// </summary>
    /// <param name="first">One character.</param>
    /// <param name="second">The other.</param>
    /// <returns>Negative when the first comes first, 0 when equal, positive otherwise.</returns>
    public static int CompareByBirth(Character first, Character second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        double? a = first.Birth.Number;
        double? b = second.Birth.Number;
        if (a == null && b == null)
        {
            return 0;
        }

        if (a == null)
        {
            return 1;
        }

        if (b == null)
        {
            return -1;
        }

        return a.Value.CompareTo(b.Value);
    }

    // Parent ID -> the children who name them (as father, mother or adoptive parent),
    // sorted by birth. A plain insertion sort keeps equal births in book order.
    private Dictionary<string, List<Character>> BuildChildrenIndex()
    {
        Dictionary<string, List<Character>> index = new Dictionary<string, List<Character>>(StringComparer.Ordinal);
        foreach (Character child in characters)
        {
            foreach (string parentId in new HashSet<string>(child.AllParentIds(), StringComparer.Ordinal))
            {
                if (!index.TryGetValue(parentId, out List<Character>? children))
                {
                    children = new List<Character>();
                    index.Add(parentId, children);
                }

                InsertByBirth(children, child);
            }
        }

        return index;
    }

    private Dictionary<string, List<Marriage>> BuildMarriageIndex()
    {
        Dictionary<string, List<Marriage>> index = new Dictionary<string, List<Marriage>>(StringComparer.Ordinal);
        foreach (Marriage marriage in marriages)
        {
            foreach (string spouseId in new[] { marriage.FirstId, marriage.SecondId })
            {
                if (!index.TryGetValue(spouseId, out List<Marriage>? list))
                {
                    list = new List<Marriage>();
                    index.Add(spouseId, list);
                }

                // Sorted by marriage number, unknown last; equal ones keep book order.
                int place = list.Count;
                while (place > 0 && Earlier(marriage.Married.Number, list[place - 1].Married.Number))
                {
                    place--;
                }

                list.Insert(place, marriage);
            }
        }

        return index;
    }

    // Puts a child after every child born the same year or earlier (stable order).
    private static void InsertByBirth(List<Character> children, Character child)
    {
        int place = children.Count;
        while (place > 0 && CompareByBirth(child, children[place - 1]) < 0)
        {
            place--;
        }

        children.Insert(place, child);
    }

    // True when number a comes strictly before number b (an unknown number comes after every known one).
    private static bool Earlier(double? a, double? b)
    {
        if (a == null)
        {
            return false;
        }

        return b == null || a.Value < b.Value;
    }

    /// <summary>
    /// A copy with many new characters and marriages at once (the lineage
    /// generator's family): the rules are checked once for all of them,
    /// which is much faster than adding them one by one.
    /// </summary>
    /// <param name="newCharacters">The new characters (new IDs; parents must exist or be among them).</param>
    /// <param name="newMarriages">The new marriages (new IDs, between existing or new characters).</param>
    /// <param name="newLineages">The new lineages (new IDs), or null for none.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithMany(IEnumerable<Character> newCharacters, IEnumerable<Marriage> newMarriages, IEnumerable<Lineage>? newLineages = null)
    {
        ArgumentNullException.ThrowIfNull(newCharacters);
        ArgumentNullException.ThrowIfNull(newMarriages);
        List<Character> list = new List<Character>(characters);
        list.AddRange(newCharacters);
        List<Marriage> marriageList = new List<Marriage>(marriages);
        marriageList.AddRange(newMarriages);
        List<Lineage> lineageList = new List<Lineage>(lineages);
        lineageList.AddRange(newLineages ?? new List<Lineage>());
        return Copy(list, marriageList, lineageList, functions, holdings);
    }

    /// <summary>A copy where someone has one more adoptive parent.</summary>
    /// <param name="link">Who adopts whom.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the person is gone, or the result would break a rule.</exception>
    public CharacterBook WithAdoption(AdoptionLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        Character child = Find(link.ChildId) ?? throw new ArgumentException("This person is no longer on the map.");
        List<string> adoptive = new List<string>(child.AdoptiveParentIds) { link.ParentId };
        return WithChanged(child with { AdoptiveParentIds = adoptive });
    }

    /// <summary>A copy with one more marriage.</summary>
    /// <param name="marriage">The new marriage (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithMarriage(Marriage marriage)
    {
        ArgumentNullException.ThrowIfNull(marriage);
        List<Marriage> list = new List<Marriage>(marriages) { marriage };
        return Copy(characters, list, lineages, functions, holdings);
    }

    /// <summary>A copy where one marriage is replaced by a changed version (same ID).</summary>
    /// <param name="marriage">The changed marriage.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no marriage has this ID, or the result would break a rule.</exception>
    public CharacterBook WithMarriageChanged(Marriage marriage)
    {
        ArgumentNullException.ThrowIfNull(marriage);
        int index = marriages.FindIndex(known => known.Id == marriage.Id);
        if (index < 0)
        {
            throw new ArgumentException("No marriage has the ID '" + marriage.Id + "'.", nameof(marriage));
        }

        List<Marriage> list = new List<Marriage>(marriages);
        list[index] = marriage;
        return Copy(characters, list, lineages, functions, holdings);
    }

    /// <summary>A copy without one marriage.</summary>
    /// <param name="marriageId">The marriage's ID.</param>
    /// <returns>The new book (this book when there is no such marriage).</returns>
    public CharacterBook WithoutMarriage(string marriageId)
    {
        if (FindMarriage(marriageId) == null)
        {
            return this;
        }

        return Copy(characters, marriages.FindAll(marriage => marriage.Id != marriageId), lineages, functions, holdings);
    }
}
