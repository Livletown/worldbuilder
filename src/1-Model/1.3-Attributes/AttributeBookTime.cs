// AttributeBookTime.cs
//
// WHAT: the second part of the AttributeBook class ("partial class": one
// class written in two files): two helpers that subset 1.4 Time (step 9)
// uses to work out the values at a date:
//   - WithValues: many values set at once, quickly;
//   - Refitted: what a value becomes when its attribute is changed (also
//     the rule of WithChangedAttribute, so both always agree).
//
// WHY A SEPARATE FILE: AttributeBook.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace Worldbuilder.Model.Attributes;

/// <summary>Helpers of the attribute book for values at a date (see the file header).</summary>
public sealed partial class AttributeBook
{
    /// <summary>
    /// A new book where many provinces get a new value (or none) for one
    /// attribute at once. Faster than calling <see cref="WithValue"/> many
    /// times, because the attribute's table is rebuilt once ("builder").
    /// Used to work out the map at a date (step 9, subset 1.4).
    /// </summary>
    /// <param name="attributeId">An existing attribute's ID.</param>
    /// <param name="newValues">Province ID to value; a null value removes the province's value.</param>
    /// <returns>The new book (this same book when the attribute does not exist).</returns>
    /// <exception cref="ArgumentException">When a value does not fit the attribute.</exception>
    public AttributeBook WithValues(string attributeId, IEnumerable<KeyValuePair<string, AttributeValue?>> newValues)
    {
        ArgumentNullException.ThrowIfNull(newValues);
        AttributeDefinition? attribute = Find(attributeId);
        if (attribute == null)
        {
            return this;
        }

        ImmutableDictionary<string, AttributeValue>.Builder table = values[attributeId].ToBuilder();
        foreach (KeyValuePair<string, AttributeValue?> entry in newValues)
        {
            if (entry.Value == null)
            {
                table.Remove(entry.Key);
                continue;
            }

            if (!entry.Value.Fits(attribute))
            {
                throw new ArgumentException("A value does not fit the attribute '" + attribute.Name + "'.", nameof(newValues));
            }

            table[entry.Key] = entry.Value;
        }

        return new AttributeBook(attributes, values.SetItem(attributeId, table.ToImmutable()));
    }

    /// <summary>
    /// What a value becomes when its attribute is changed (the rule of
    /// <see cref="WithChangedAttribute"/>, also used for dated values in
    /// step 9): the same value when it still fits; in a group family, the
    /// nearest larger group left when its own group was removed; otherwise
    /// null (the value is dropped).
    /// </summary>
    /// <param name="oldDefinition">The attribute before the change.</param>
    /// <param name="newDefinition">The attribute after the change (same ID and kind).</param>
    /// <param name="value">A value that fitted the old attribute.</param>
    /// <returns>The value to keep, or null.</returns>
    public static AttributeValue? Refitted(AttributeDefinition oldDefinition, AttributeDefinition newDefinition, AttributeValue value)
    {
        ArgumentNullException.ThrowIfNull(oldDefinition);
        ArgumentNullException.ThrowIfNull(newDefinition);
        ArgumentNullException.ThrowIfNull(value);
        if (value.Fits(newDefinition))
        {
            return value;
        }

        // A province whose own group was removed stays in the nearest
        // larger group that is left, so removing an area (or the whole
        // "Area" level) does not take its provinces out of their region.
        if (newDefinition.Kind == AttributeKind.Groups && value.Kind == AttributeKind.Groups)
        {
            return NearestGroupLeft(oldDefinition, newDefinition, value.ChoiceId!);
        }

        // The same for states (format 1.12): a province whose own state was
        // removed stays in the nearest state above it that is left.
        if (newDefinition.Kind == AttributeKind.States && value.Kind == AttributeKind.States)
        {
            return NearestStateLeft(oldDefinition, newDefinition, value.ChoiceId!);
        }

        return null;
    }

    // The first state, going up the links in the old attribute, that still
    // exists in the new one; null when none is left.
    private static AttributeValue? NearestStateLeft(AttributeDefinition oldStates, AttributeDefinition newStates, string stateId)
    {
        foreach (PoliticalState state in oldStates.UpperChain(stateId))
        {
            if (newStates.FindState(state.Id) != null)
            {
                return AttributeValue.FromState(state.Id);
            }
        }

        return null;
    }

    // The first group, going up the parents in the old family, that still
    // exists in the new one; null when none is left.
    private static AttributeValue? NearestGroupLeft(AttributeDefinition oldFamily, AttributeDefinition newFamily, string groupId)
    {
        ProvinceGroup? group = oldFamily.FindGroup(groupId);
        for (int steps = 0; group != null && steps <= oldFamily.Levels.Count; steps++)
        {
            if (newFamily.FindGroup(group.Id) != null)
            {
                return AttributeValue.FromGroup(group.Id);
            }

            group = group.ParentId == null ? null : oldFamily.FindGroup(group.ParentId);
        }

        return null;
    }
}
