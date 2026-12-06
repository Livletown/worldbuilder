// AttributeBook.cs
//
// WHAT: all the attributes of a map and every province's values: the list
// of attributes the user created (in the user's order), and for each
// attribute, which province has which value.
//
// WHY IT IS NEVER CHANGED ("immutable"): every change gives a NEW book and
// leaves the old one as it was. Undo then only has to keep the old book
// and put it back (MapEditor, subset 1.5). This is cheap because the new
// book shares almost all its memory with the old one: the values are kept
// in "immutable dictionaries" (System.Collections.Immutable, part of .NET),
// which copy only the small part of their inner tree that changed. A
// change costs about log2(n) steps, so setting one value among 5,000
// provinces touches about 13 tree nodes, not 5,000 entries.
//
// Two helpers used to work out values at a date (step 9) are in
// AttributeBookTime.cs (this is a "partial class": one class in two files).
//
// The book checks that every value fits its attribute (the right kind; an
// existing choice for a category). It does not know which provinces exist:
// MapEditor and the file reader take care of that.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Worldbuilder.Model.Attributes;

/// <summary>
/// The attributes of a map and the provinces' values (see the file header).
/// Example: <c>AttributeBook book = AttributeBook.Empty.WithNewAttribute(culture).WithValue(culture.Id, "pv-1", AttributeValue.FromChoice("ch-1"));</c>
/// </summary>
public sealed partial class AttributeBook
{
    /// <summary>A book with no attribute.</summary>
    public static readonly AttributeBook Empty = new AttributeBook(
        ImmutableList<AttributeDefinition>.Empty,
        ImmutableDictionary.Create<string, ImmutableDictionary<string, AttributeValue>>(StringComparer.Ordinal));

    // The attributes, in the user's order.
    private readonly ImmutableList<AttributeDefinition> attributes;

    // Attribute ID -> (province ID -> value). Every attribute has an entry,
    // perhaps empty; a province without a value simply has no entry.
    private readonly ImmutableDictionary<string, ImmutableDictionary<string, AttributeValue>> values;

    private AttributeBook(ImmutableList<AttributeDefinition> attributes,
        ImmutableDictionary<string, ImmutableDictionary<string, AttributeValue>> values)
    {
        this.attributes = attributes;
        this.values = values;
    }

    /// <summary>The attributes, in the user's order.</summary>
    public IReadOnlyList<AttributeDefinition> Attributes
    {
        get { return attributes; }
    }

    /// <summary>Finds an attribute by ID.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The attribute, or null when there is none with that ID.</returns>
    public AttributeDefinition? Find(string attributeId)
    {
        foreach (AttributeDefinition attribute in attributes)
        {
            if (attribute.Id == attributeId)
            {
                return attribute;
            }
        }

        return null;
    }

    /// <summary>One province's value for one attribute.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The value, or null when the province has none (or the attribute does not exist).</returns>
    public AttributeValue? ValueOf(string attributeId, string provinceId)
    {
        if (values.TryGetValue(attributeId, out ImmutableDictionary<string, AttributeValue>? table)
            && table.TryGetValue(provinceId, out AttributeValue? value))
        {
            return value;
        }

        return null;
    }

    /// <summary>Every province's value for one attribute.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>Province ID to value (empty when the attribute does not exist).</returns>
    public IReadOnlyDictionary<string, AttributeValue> ValuesOf(string attributeId)
    {
        if (values.TryGetValue(attributeId, out ImmutableDictionary<string, AttributeValue>? table))
        {
            return table;
        }

        return ImmutableDictionary<string, AttributeValue>.Empty;
    }

    /// <summary>A new book with one more attribute, at the end of the list, with no values yet.</summary>
    /// <param name="attribute">The new attribute.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When an attribute with the same ID already exists.</exception>
    public AttributeBook WithNewAttribute(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        if (Find(attribute.Id) != null)
        {
            throw new ArgumentException("An attribute with the ID '" + attribute.Id + "' already exists.", nameof(attribute));
        }

        ImmutableDictionary<string, AttributeValue> noValues = ImmutableDictionary.Create<string, AttributeValue>(StringComparer.Ordinal);
        return new AttributeBook(attributes.Add(attribute), values.Add(attribute.Id, noValues));
    }

    /// <summary>
    /// A new book where an attribute is replaced by a changed version with
    /// the same ID and kind (new name, choices, scale or colours). Values
    /// that no longer fit (their choice was removed) are dropped; in a group
    /// family, a province whose group was removed moves to the nearest larger group left.
    /// </summary>
    /// <param name="attribute">The changed attribute.</param>
    /// <returns>The new book, or this same book when nothing changed.</returns>
    /// <exception cref="ArgumentException">When no attribute has that ID, or the kind differs.</exception>
    public AttributeBook WithChangedAttribute(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        AttributeDefinition old = Find(attribute.Id)
            ?? throw new ArgumentException("No attribute has the ID '" + attribute.Id + "'.", nameof(attribute));
        if (old.Kind != attribute.Kind)
        {
            throw new ArgumentException("An attribute cannot change its kind; create a new attribute instead.", nameof(attribute));
        }

        if (old.SameAs(attribute))
        {
            return this;
        }

        ImmutableDictionary<string, AttributeValue> table = values[attribute.Id];
        foreach (KeyValuePair<string, AttributeValue> entry in values[attribute.Id])
        {
            if (entry.Value.Fits(attribute))
            {
                continue;
            }

            AttributeValue? kept = Refitted(old, attribute, entry.Value);
            table = kept == null ? table.Remove(entry.Key) : table.SetItem(entry.Key, kept);
        }

        return new AttributeBook(attributes.Replace(old, attribute), values.SetItem(attribute.Id, table));
    }

    /// <summary>
    /// The provinces in a group of a family, directly or through a smaller
    /// group inside it (step 7 part B), sorted by ID. Example: every
    /// province of the region "Brittany", whatever its area.
    /// </summary>
    /// <param name="familyId">The family's ID.</param>
    /// <param name="groupId">The group's ID.</param>
    /// <returns>The province IDs (empty when the family or the group does not exist).</returns>
    public List<string> ProvincesInGroup(string familyId, string groupId)
    {
        List<string> members = new List<string>();
        AttributeDefinition? family = Find(familyId);
        ProvinceGroup? group = family?.FindGroup(groupId);
        if (family == null || group == null)
        {
            return members;
        }

        foreach (KeyValuePair<string, AttributeValue> entry in values[familyId])
        {
            // Through every parent (format 1.10: in an overlapping family a
            // province may be in several groups of this level).
            if (family.GroupsAtLevel(entry.Value.ChoiceId!, group.LevelId).Exists(found => found.Id == groupId))
            {
                members.Add(entry.Key);
            }
        }

        members.Sort(StringComparer.Ordinal);
        return members;
    }

    /// <summary>
    /// Every tag used by the attributes and groups of this book (format 1.10),
    /// each once (capitals ignored), sorted A to Z.
    /// </summary>
    /// <returns>A new list, empty when nothing is tagged.</returns>
    public List<string> AllTags()
    {
        List<string> all = new List<string>();
        foreach (AttributeDefinition attribute in Attributes)
        {
            all.AddRange(attribute.Tags);
            foreach (ProvinceGroup group in attribute.Groups)
            {
                all.AddRange(group.Tags);
            }
        }

        List<string> tags = new List<string>(TagList.Clean(all));
        tags.Sort(StringComparer.OrdinalIgnoreCase);
        return tags;
    }

    /// <summary>A new book without an attribute and without its values.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The new book, or this same book when there is no such attribute.</returns>
    public AttributeBook WithoutAttribute(string attributeId)
    {
        AttributeDefinition? old = Find(attributeId);
        if (old == null)
        {
            return this;
        }

        return new AttributeBook(attributes.Remove(old), values.Remove(attributeId));
    }

    /// <summary>A new book where one province has a new value (or none) for one attribute.</summary>
    /// <param name="attributeId">An existing attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="value">The value, or null to remove the province's value.</param>
    /// <returns>The new book, or this same book when the value was already so.</returns>
    /// <exception cref="ArgumentException">When the attribute does not exist or the value does not fit it.</exception>
    public AttributeBook WithValue(string attributeId, string provinceId, AttributeValue? value)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        AttributeDefinition attribute = Find(attributeId)
            ?? throw new ArgumentException("No attribute has the ID '" + attributeId + "'.", nameof(attributeId));
        if (value != null && !value.Fits(attribute))
        {
            throw new ArgumentException("This value does not fit the attribute '" + attribute.Name + "'.", nameof(value));
        }

        ImmutableDictionary<string, AttributeValue> table = values[attributeId];
        table.TryGetValue(provinceId, out AttributeValue? current);
        if (Equals(current, value))
        {
            return this;
        }

        table = value == null ? table.Remove(provinceId) : table.SetItem(provinceId, value);
        return new AttributeBook(attributes, values.SetItem(attributeId, table));
    }

    /// <summary>
    /// A new book holding only the values of the given provinces (values of
    /// provinces that no longer exist are dropped, for example before saving).
    /// </summary>
    /// <param name="keep">Says whether a province ID is to be kept.</param>
    /// <returns>The new book, or this same book when nothing was dropped.</returns>
    public AttributeBook OnlyProvinces(Func<string, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        ImmutableDictionary<string, ImmutableDictionary<string, AttributeValue>> kept = values;
        foreach (KeyValuePair<string, ImmutableDictionary<string, AttributeValue>> entry in values)
        {
            ImmutableDictionary<string, AttributeValue> table = entry.Value;
            foreach (string provinceId in entry.Value.Keys)
            {
                if (!keep(provinceId))
                {
                    table = table.Remove(provinceId);
                }
            }

            if (!ReferenceEquals(table, entry.Value))
            {
                kept = kept.SetItem(entry.Key, table);
            }
        }

        return ReferenceEquals(kept, values) ? this : new AttributeBook(attributes, kept);
    }
}
