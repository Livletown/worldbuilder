// CharacterBookAttributes.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// character attributes (format 1.16, spec 1.1), such as "Religion" or
// "Culture", that the user creates for PEOPLE, apart from the province
// attributes:
//   - questions: CharacterAttributes, FindCharacterAttribute;
//   - changes, each giving a NEW book: WithCharacterAttribute (add),
//     WithCharacterAttributeChanged (a removed choice leaves the people
//     who had it), WithoutCharacterAttribute (every value goes too),
//     WithCharacterValue (set or clear one dated value of one person).
//
// WHY THE SAME DEFINITIONS AS PROVINCES (AttributeDefinition, subset 1.3):
// the spec says "exactly like province attributes": the same four kinds
// (category, number, text, yes/no), the same colours, tags and "hidden".
// Reusing the class gives the same dialog, words and colours for free.
// Group families and states are not offered: they group provinces, not
// people.
//
// WHY THEY LIVE IN THIS BOOK, NOT IN THE ATTRIBUTE BOOK: the values belong
// to characters (Character.Values), so keeping the definitions next to
// them lets one command change both in one undo step, and the book's
// rules (CharacterAttributeRules.cs) can check that every value fits.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The character attributes part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<AttributeDefinition> characterAttributes;
    private readonly Dictionary<string, AttributeDefinition> characterAttributesById = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);

    /// <summary>Every character attribute, in the order they were made in.</summary>
    public IReadOnlyList<AttributeDefinition> CharacterAttributes
    {
        get { return characterAttributes; }
    }

    /// <summary>Finds a character attribute by ID.</summary>
    /// <param name="id">The attribute's ID (null gives null).</param>
    /// <returns>The attribute, or null when there is none with this ID.</returns>
    public AttributeDefinition? FindCharacterAttribute(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return characterAttributesById.TryGetValue(id, out AttributeDefinition? found) ? found : null;
    }

    /// <summary>Every tag of the character attributes, once each, sorted (capitals ignored).</summary>
    /// <returns>A new list.</returns>
    public List<string> CharacterAttributeTags()
    {
        List<string> all = new List<string>();
        foreach (AttributeDefinition attribute in characterAttributes)
        {
            all.AddRange(attribute.Tags);
        }

        List<string> tags = new List<string>(TagList.Clean(all));
        tags.Sort(StringComparer.OrdinalIgnoreCase);
        return tags;
    }

    /// <summary>A copy with one more character attribute.</summary>
    /// <param name="attribute">The new attribute (a new ID; category, number, text or yes/no).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithCharacterAttribute(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        List<AttributeDefinition> list = new List<AttributeDefinition>(characterAttributes) { attribute };
        return new CharacterBook(characters, marriages, lineages, functions, holdings, list, stateAttributes, stateValues, relationKinds, relations, leagues, flags, claims);
    }

    /// <summary>
    /// A copy where one character attribute is replaced by a changed version
    /// (same ID). Values that no longer fit (a removed choice) are taken
    /// from the people who had them, in the same new book.
    /// </summary>
    /// <param name="attribute">The changed attribute.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no attribute has this ID, or the result would break a rule.</exception>
    public CharacterBook WithCharacterAttributeChanged(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        int index = characterAttributes.FindIndex(known => known.Id == attribute.Id);
        if (index < 0)
        {
            throw new ArgumentException("No character attribute has the ID '" + attribute.Id + "'.", nameof(attribute));
        }

        List<AttributeDefinition> list = new List<AttributeDefinition>(characterAttributes);
        list[index] = attribute;
        List<Character> people = PeopleKeeping(value => value.AttributeId != attribute.Id || value.Value.Fits(attribute));
        return new CharacterBook(people, marriages, lineages, functions, holdings, list, stateAttributes, stateValues, relationKinds, relations, leagues, flags, claims);
    }

    /// <summary>A copy without one character attribute and without every value of it.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The new book (this book when there is no such attribute).</returns>
    public CharacterBook WithoutCharacterAttribute(string attributeId)
    {
        if (FindCharacterAttribute(attributeId) == null)
        {
            return this;
        }

        List<AttributeDefinition> list = characterAttributes.FindAll(attribute => attribute.Id != attributeId);
        List<Character> people = PeopleKeeping(value => value.AttributeId != attributeId);
        return new CharacterBook(people, marriages, lineages, functions, holdings, list, stateAttributes, stateValues, relationKinds, relations, leagues, flags, claims);
    }

    /// <summary>
    /// A copy where one person's value of one attribute, starting at one
    /// number, is set (replacing an entry with the same start) or cleared.
    /// </summary>
    /// <param name="characterId">The person's ID.</param>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <param name="from">The start (null for "from the start").</param>
    /// <param name="value">The value, or null to remove the entry with this start.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When there is no such person, or the result would break a rule (a value that does not fit).</exception>
    public CharacterBook WithCharacterValue(string characterId, string attributeId, double? from, AttributeValue? value)
    {
        Character person = Find(characterId) ?? throw new ArgumentException("No character has the ID '" + characterId + "'.", nameof(characterId));
        List<CharacterValue> entries = new List<CharacterValue>();
        bool placed = false;
        foreach (CharacterValue entry in person.Values)
        {
            if (entry.AttributeId == attributeId && entry.StartsAt(from))
            {
                if (value != null)
                {
                    entries.Add(new CharacterValue(attributeId, from, value) { Extras = entry.Extras });  // keeps its place in the list
                }

                placed = true;
                continue;
            }

            entries.Add(entry);
        }

        if (!placed && value != null)
        {
            entries.Add(new CharacterValue(attributeId, from, value));
        }

        return WithChanged(person with { Values = entries });
    }

    // Every character, each keeping only the values the test accepts.
    private List<Character> PeopleKeeping(Predicate<CharacterValue> keep)
    {
        List<Character> people = new List<Character>();
        foreach (Character person in characters)
        {
            List<CharacterValue> kept = new List<CharacterValue>();
            foreach (CharacterValue value in person.Values)
            {
                if (keep(value))
                {
                    kept.Add(value);
                }
            }

            people.Add(kept.Count == person.Values.Count ? person : person with { Values = kept });
        }

        return people;
    }

    // A new book with other lists and THIS book's character attributes and
    // state attributes and values (format 1.18): every change of
    // characters, marriages, lineages or functions goes through here, so
    // none of them loses the attributes.
    private CharacterBook Copy(IEnumerable<Character> people, IEnumerable<Marriage> marriageList, IEnumerable<Lineage> lineageList,
        IEnumerable<StateFunction> functionList, IEnumerable<Holding> holdingList)
    {
        return new CharacterBook(people, marriageList, lineageList, functionList, holdingList, characterAttributes, stateAttributes, stateValues, relationKinds, relations, leagues, flags, claims);
    }
}
