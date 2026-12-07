// StateAttributeRules.cs
//
// WHAT: the rules of the state attributes (format 1.18, spec 2.4),
// written in one place:
//   1. every state attribute ID is unique;
//   2. a state attribute is a category, a number, a text or yes/no (or a
//      kind from a newer app, kept unchanged): the same four kinds as for
//      people (CharacterAttributeRules.IsAllowedKind); group families and
//      states gather provinces, not states;
//   3. every state value names an existing state attribute and fits it
//      (same kind; for a category, an existing choice);
//   4. a state has at most one value of an attribute per start number
//      (two values "from 1205" could not say which one holds).
// The state a value names is NOT checked (StateValue.cs says why).
//
// WHY ONE PLACE: the book's constructor (every change) and the file reader
// (subset 2.1, a file edited by hand) use the very same rules, so a book the
// app accepts is always one it can save and open again.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the state attributes (see the file header).</summary>
public static class StateAttributeRules
{
    /// <summary>Adds one plain sentence per broken rule.</summary>
    /// <param name="attributes">The state attributes.</param>
    /// <param name="values">The states' dated values.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<AttributeDefinition> attributes, IReadOnlyList<StateValue> values, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(problems);
        Dictionary<string, AttributeDefinition> byId = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in attributes)
        {
            if (!byId.TryAdd(attribute.Id, attribute))
            {
                problems.Add("Two state attributes share the ID '" + attribute.Id + "'.");
            }

            if (!CharacterAttributeRules.IsAllowedKind(attribute.Kind))
            {
                problems.Add("The state attribute '" + attribute.Name + "' is a " + attribute.Kind
                    + "; only categories, numbers, texts and yes/no can describe states.");
            }
        }

        HashSet<string> starts = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateValue value in values)
        {
            if (!byId.TryGetValue(value.AttributeId, out AttributeDefinition? attribute))
            {
                problems.Add("The state '" + value.StateId + "' has a value of '" + value.AttributeId + "', which is not a state attribute.");
                continue;
            }

            if (!value.Value.Fits(attribute))
            {
                problems.Add("The state '" + value.StateId + "''s value of '" + attribute.Name + "' (" + value.FromInWords + ") does not fit it.");
            }

            // The start written as text, so "from the start" and each number are told apart.
            string start = value.StateId + "|" + value.AttributeId + "|"
                + (value.From == null ? "start" : value.From.Value.ToString("R", CultureInfo.InvariantCulture));
            if (!starts.Add(start))
            {
                problems.Add("The state '" + value.StateId + "' has two values of '" + attribute.Name + "' " + value.FromInWords + ".");
            }
        }
    }
}
