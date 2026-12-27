// CharacterBookStates.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// STATE attributes (format 1.18, spec 2.4), such as "Political system" or
// "Serfdom", that the user creates for states, and the dated values each
// state has:
//   - questions: StateAttributes, FindStateAttribute, StateAttributeTags,
//     StateValues, StateValuesOf (one state's entries of one attribute),
//     StateValueAt (the value in force at a number);
//   - changes, each giving a NEW book: WithStateAttribute (add),
//     WithStateAttributeChanged (a removed choice leaves the states that
//     had it), WithoutStateAttribute (every value goes too),
//     WithStateValue (set or clear one dated value of one state),
//     WithoutStateValuesOfStates (when states are removed).
//
// WHY THE SAME DEFINITIONS AS PROVINCES (AttributeDefinition, subset 1.3):
// the spec says "the same four kinds as provinces", and "tags and hiding
// work as for province attributes". Reusing the class gives the same
// dialog, words and colours for free, as for character attributes.
//
// WHY IN THIS BOOK, NEXT TO THE FUNCTIONS (and not in the attribute book,
// subset 1.3, where the states themselves live): like a function, a value
// names its state by ID only, and is dated by a plain number, not by the
// history's date list. The book already gives undo, the map modes already
// read it at a number (FunctionMapModes.cs), and keeping values and their
// definitions together lets one command change both in one undo step.
//
// A STATE'S VALUE IS NOT GIVEN TO ITS PROVINCES (spec 2.4): the provinces
// keep only their own attributes; the map modes colour each province by
// the value of a state it lies in (StateValueMapModes.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The state attributes part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<AttributeDefinition> stateAttributes;
    private readonly List<StateValue> stateValues;
    private readonly Dictionary<string, AttributeDefinition> stateAttributesById = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);

    // State and attribute -> their entries, built the first time it is needed (EntriesOf).
    private Dictionary<string, List<StateValue>>? stateValuesByKey;

    /// <summary>Every state attribute, in the order they were made in.</summary>
    public IReadOnlyList<AttributeDefinition> StateAttributes
    {
        get { return stateAttributes; }
    }

    /// <summary>Every dated value of every state, in the order they were set in.</summary>
    public IReadOnlyList<StateValue> StateValues
    {
        get { return stateValues; }
    }

    /// <summary>Finds a state attribute by ID.</summary>
    /// <param name="id">The attribute's ID (null gives null).</param>
    /// <returns>The attribute, or null when there is none with this ID.</returns>
    public AttributeDefinition? FindStateAttribute(string? id)
    {
        if (id == null)
        {
            return null;
        }

        return stateAttributesById.TryGetValue(id, out AttributeDefinition? found) ? found : null;
    }

    /// <summary>Every tag of the state attributes, once each, sorted (capitals ignored).</summary>
    /// <returns>A new list.</returns>
    public List<string> StateAttributeTags()
    {
        List<string> all = new List<string>();
        foreach (AttributeDefinition attribute in stateAttributes)
        {
            all.AddRange(attribute.Tags);
        }

        List<string> tags = new List<string>(TagList.Clean(all));
        tags.Sort(StringComparer.OrdinalIgnoreCase);
        return tags;
    }

    /// <summary>One state's entries of one attribute, earliest first ("from the start" before any number).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <returns>A new list (empty when the state has no value of it).</returns>
    public List<StateValue> StateValuesOf(string stateId, string attributeId)
    {
        List<StateValue> sorted = new List<StateValue>(EntriesOf(stateId, attributeId));
        sorted.Sort((a, b) => (a.From ?? double.NegativeInfinity).CompareTo(b.From ?? double.NegativeInfinity));
        return sorted;
    }

    /// <summary>
    /// The value a state has of an attribute at a number: the entry with the
    /// latest start at or before it ("from the start" counts as the earliest).
    /// Example: Political system "Monarchy" from the start and "Republic"
    /// from 1300 give "Monarchy" at 1250 and "Republic" at 1300.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="at">The number looked at (minus infinity: only "from the start" counts).</param>
    /// <returns>The value, or null when the state has none then.</returns>
    public AttributeValue? StateValueAt(string stateId, string attributeId, double at)
    {
        StateValue? best = null;
        foreach (StateValue entry in EntriesOf(stateId, attributeId))
        {
            if (!entry.HasBegunAt(at))
            {
                continue;
            }

            // A later start wins; "from the start" (null) is the earliest of all.
            if (best == null || (entry.From != null && (best.From == null || entry.From.Value > best.From.Value)))
            {
                best = entry;
            }
        }

        return best?.Value;
    }

    // The entries of one state and attribute, in the order they were set
    // in, from the index (built the first time; asked once per province by
    // the map modes, so a walk over every value each time would be slow).
    private IReadOnlyList<StateValue> EntriesOf(string stateId, string attributeId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        ArgumentNullException.ThrowIfNull(attributeId);
        if (stateValuesByKey == null)
        {
            Dictionary<string, List<StateValue>> index = new Dictionary<string, List<StateValue>>(StringComparer.Ordinal);
            foreach (StateValue entry in stateValues)
            {
                string entryKey = KeyOf(entry.StateId, entry.AttributeId);
                if (!index.TryGetValue(entryKey, out List<StateValue>? list))
                {
                    list = new List<StateValue>();
                    index[entryKey] = list;
                }

                list.Add(entry);
            }

            stateValuesByKey = index;
        }

        return stateValuesByKey.TryGetValue(KeyOf(stateId, attributeId), out List<StateValue>? found) ? found : Array.Empty<StateValue>();
    }

    /// <summary>A copy with one more state attribute.</summary>
    /// <param name="attribute">The new attribute (a new ID; category, number, text or yes/no).</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithStateAttribute(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        List<AttributeDefinition> list = new List<AttributeDefinition>(stateAttributes) { attribute };
        return WithStateLists(list, stateValues);
    }

    /// <summary>
    /// A copy where one state attribute is replaced by a changed version
    /// (same ID). Values that no longer fit (a removed choice) are taken
    /// from the states that had them, in the same new book.
    /// </summary>
    /// <param name="attribute">The changed attribute.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no attribute has this ID, or the result would break a rule.</exception>
    public CharacterBook WithStateAttributeChanged(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        int index = stateAttributes.FindIndex(known => known.Id == attribute.Id);
        if (index < 0)
        {
            throw new ArgumentException("No state attribute has the ID '" + attribute.Id + "'.", nameof(attribute));
        }

        List<AttributeDefinition> list = new List<AttributeDefinition>(stateAttributes);
        list[index] = attribute;
        List<StateValue> kept = stateValues.FindAll(value => value.AttributeId != attribute.Id || value.Value.Fits(attribute));
        return WithStateLists(list, kept);
    }

    /// <summary>A copy without one state attribute and without every value of it.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The new book (this book when there is no such attribute).</returns>
    public CharacterBook WithoutStateAttribute(string attributeId)
    {
        if (FindStateAttribute(attributeId) == null)
        {
            return this;
        }

        List<AttributeDefinition> list = stateAttributes.FindAll(attribute => attribute.Id != attributeId);
        List<StateValue> kept = stateValues.FindAll(value => value.AttributeId != attributeId);
        return WithStateLists(list, kept);
    }

    /// <summary>
    /// A copy where one state's value of one attribute, starting at one
    /// number, is set (replacing an entry with the same start) or cleared.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="from">The start (null for "from the start").</param>
    /// <param name="value">The value, or null to remove the entry with this start.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the result would break a rule (no such attribute, a value that does not fit).</exception>
    public CharacterBook WithStateValue(string stateId, string attributeId, double? from, AttributeValue? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        List<StateValue> entries = new List<StateValue>();
        bool placed = false;
        foreach (StateValue entry in stateValues)
        {
            if (entry.Matches(stateId, attributeId, from))
            {
                if (value != null)
                {
                    entries.Add(new StateValue(stateId, attributeId, from, value) { Extras = entry.Extras });  // keeps its place in the list
                }

                placed = true;
                continue;
            }

            entries.Add(entry);
        }

        if (!placed && value != null)
        {
            entries.Add(new StateValue(stateId, attributeId, from, value));
        }

        return WithStateLists(stateAttributes, entries);
    }

    /// <summary>A copy with the values of new states (pasted ones), all at once.</summary>
    /// <param name="added">The values.</param>
    /// <returns>The new book (this book for an empty list).</returns>
    /// <exception cref="ArgumentException">When the result would break a rule.</exception>
    public CharacterBook WithStateValuesAdded(IReadOnlyCollection<StateValue> added)
    {
        ArgumentNullException.ThrowIfNull(added);
        List<StateValue> all = new List<StateValue>(stateValues);
        all.AddRange(added);
        return added.Count == 0 ? this : WithStateLists(stateAttributes, all);
    }

    /// <summary>
    /// A copy without the values of the given states (they were removed, in
    /// the same undo step). Values of states that were already missing
    /// (kept from a file) are not touched.
    /// </summary>
    /// <param name="stateIds">The IDs of the removed states.</param>
    /// <returns>The new book (this book when none of these states has a value).</returns>
    public CharacterBook WithoutStateValuesOfStates(ICollection<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(stateIds);
        List<StateValue> kept = stateValues.FindAll(value => !stateIds.Contains(value.StateId));
        return kept.Count == stateValues.Count ? this : WithStateLists(stateAttributes, kept);
    }

    // A new book with other state lists and everything else of this book.
    private CharacterBook WithStateLists(IEnumerable<AttributeDefinition> attributeList, IEnumerable<StateValue> valueList)
    {
        return new CharacterBook(characters, marriages, lineages, functions, holdings, characterAttributes, attributeList, valueList, relationKinds, relations, leagues, flags, claims);
    }

    // The index key of a state and an attribute; IDs never hold a line break.
    private static string KeyOf(string stateId, string attributeId)
    {
        return stateId + "\n" + attributeId;
    }
}
