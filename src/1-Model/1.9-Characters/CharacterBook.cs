// CharacterBook.cs
//
// WHAT: every character and every marriage of a map, and the family
// questions the rest of the app asks: who are this person's children,
// spouses, siblings? Like the attribute book (subset 1.3), it is never
// changed: WithAdded, WithChanged, WithRemoved... each return a NEW book.
//
// WHY NEVER CHANGED: undo keeps the book before a command and puts it back
// (MapEditorCharacters.cs in subset 1.5); nothing can change a book that
// an undo step still holds.
//
// WHY THE INDEXES ARE BUILT LATE: a new book is made at every edit; most
// edits never ask for children or marriages, so the indexes (parent ->
// children, character -> marriages) are built only the first time they are
// needed, then kept (the book never changes, so they stay right).
//
// The rules a book must follow (parents exist, nobody is their own
// ancestor...) are in CharacterRules.cs; the constructor refuses a book
// that breaks them, so a book in memory is always sound.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// The characters and marriages of a map (see the file header).
/// Example: <c>CharacterBook.Empty.WithAdded(new Character("ch-1", "Robert"))</c>.
/// </summary>
public sealed class CharacterBook
{
    /// <summary>A book with no character and no marriage.</summary>
    public static readonly CharacterBook Empty = new CharacterBook(new List<Character>(), new List<Marriage>());

    private readonly List<Character> characters;
    private readonly List<Marriage> marriages;
    private readonly Dictionary<string, Character> charactersById = new Dictionary<string, Character>(StringComparer.Ordinal);
    private readonly Dictionary<string, Marriage> marriagesById = new Dictionary<string, Marriage>(StringComparer.Ordinal);

    // Built the first time they are needed (see the file header).
    private Dictionary<string, List<Character>>? childrenByParent;
    private Dictionary<string, List<Marriage>>? marriagesByCharacter;

    /// <summary>Creates a book (the lists are copied).</summary>
    /// <param name="characters">The characters, in the order to keep (the order they were made in).</param>
    /// <param name="marriages">The marriages, in the order to keep.</param>
    /// <exception cref="ArgumentException">When the book breaks a rule of CharacterRules (the message says which).</exception>
    public CharacterBook(IEnumerable<Character> characters, IEnumerable<Marriage> marriages)
    {
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(marriages);
        this.characters = new List<Character>(characters);
        this.marriages = new List<Marriage>(marriages);
        List<string> problems = CharacterRules.FindProblems(this.characters, this.marriages);
        if (problems.Count > 0)
        {
            throw new ArgumentException(problems[0]);
        }

        foreach (Character character in this.characters)
        {
            charactersById.Add(character.Id, character);
        }

        foreach (Marriage marriage in this.marriages)
        {
            marriagesById.Add(marriage.Id, marriage);
        }
    }

    /// <summary>Every character, in the order they were made in.</summary>
    public IReadOnlyList<Character> Characters
    {
        get { return characters; }
    }

    /// <summary>Every marriage, in the order they were made in.</summary>
    public IReadOnlyList<Marriage> Marriages
    {
        get { return marriages; }
    }

    /// <summary>True when the book has no character (and so no marriage).</summary>
    public bool IsEmpty
    {
        get { return characters.Count == 0 && marriages.Count == 0; }
    }

    /// <summary>Finds a character by ID.</summary>
    /// <param name="id">The character's ID.</param>
    /// <returns>The character, or null when there is none with this ID.</returns>
    public Character? Find(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return charactersById.TryGetValue(id, out Character? found) ? found : null;
    }

    /// <summary>Finds a marriage by ID.</summary>
    /// <param name="id">The marriage's ID.</param>
    /// <returns>The marriage, or null when there is none with this ID.</returns>
    public Marriage? FindMarriage(string id)
    {
        return marriagesById.TryGetValue(id, out Marriage? found) ? found : null;
    }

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

    /// <summary>A copy with one more character.</summary>
    /// <param name="character">The new character (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithAdded(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        List<Character> list = new List<Character>(characters) { character };
        return new CharacterBook(list, marriages);
    }

    /// <summary>A copy where one character is replaced by a changed version (same ID).</summary>
    /// <param name="character">The changed character.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no character has this ID, or the result would break a rule.</exception>
    public CharacterBook WithChanged(Character character)
    {
        ArgumentNullException.ThrowIfNull(character);
        int index = characters.FindIndex(known => known.Id == character.Id);
        if (index < 0)
        {
            throw new ArgumentException("No character has the ID '" + character.Id + "'.", nameof(character));
        }

        List<Character> list = new List<Character>(characters);
        list[index] = character;
        return new CharacterBook(list, marriages);
    }

    /// <summary>
    /// A copy without one character. Every link to them goes too: they are
    /// no longer anyone's father, mother or adoptive parent, and their
    /// marriages are removed. Undo brings everything back.
    /// </summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>The new book (this book when there is no such character).</returns>
    public CharacterBook WithRemoved(string characterId)
    {
        if (Find(characterId) == null)
        {
            return this;
        }

        List<Character> list = new List<Character>();
        foreach (Character character in characters)
        {
            if (character.Id != characterId)
            {
                list.Add(WithoutParent(character, characterId));
            }
        }

        List<Marriage> keptMarriages = marriages.FindAll(marriage => !marriage.Joins(characterId));
        return new CharacterBook(list, keptMarriages);
    }

    /// <summary>A copy with one more marriage.</summary>
    /// <param name="marriage">The new marriage (its ID must be new).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithMarriage(Marriage marriage)
    {
        ArgumentNullException.ThrowIfNull(marriage);
        List<Marriage> list = new List<Marriage>(marriages) { marriage };
        return new CharacterBook(characters, list);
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
        return new CharacterBook(characters, list);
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

        return new CharacterBook(characters, marriages.FindAll(marriage => marriage.Id != marriageId));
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

    // The same character without the given parent (as father, mother or adoptive parent).
    private static Character WithoutParent(Character character, string parentId)
    {
        bool linked = character.FatherId == parentId || character.MotherId == parentId || character.AllParentIds().Contains(parentId);
        if (!linked)
        {
            return character;
        }

        List<string> adoptive = new List<string>(character.AdoptiveParentIds);
        adoptive.Remove(parentId);
        return character with
        {
            FatherId = character.FatherId == parentId ? null : character.FatherId,
            MotherId = character.MotherId == parentId ? null : character.MotherId,
            AdoptiveParentIds = adoptive,
        };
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
}
