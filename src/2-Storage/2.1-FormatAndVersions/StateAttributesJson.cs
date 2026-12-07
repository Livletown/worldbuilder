// StateAttributesJson.cs
//
// WHAT: reads and writes the state attributes (format 1.18, subset 1.9):
// the optional top-level "stateAttributes" list, laid out exactly like
// "attributes" (AttributesJson.cs), and the optional top-level
// "stateValues" list, one entry per dated value of one state. Example:
//   "stateAttributes": [
//     { "id": "at-12", "name": "Political system", "kind": "category",
//       "choices": [ { "id": "cc-5", "name": "Monarchy", "colour": "#8e24aa" },
//                    { "id": "cc-6", "name": "Republic", "colour": "#43a047" } ] } ],
//   "stateValues": [
//     { "state": "st-1", "attribute": "at-12", "value": "cc-5" },
//     { "state": "st-1", "attribute": "at-12", "from": 1300, "value": "cc-6" } ]
// "from" is left out for "from the start". A value is written as for a
// province (ProvinceValuesJson.WriteValue): a choice's ID, a number, a
// text, true or false.
//
// WHY ONE TOP-LEVEL LIST OF VALUES (and not "values" inside each state):
// the states live inside the States attributes, whose layout older apps
// check; a separate list keeps the states as they were, and an older app
// keeps the whole list as an unknown top-level field.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside an attribute, a choice or a value are KEPT,
//     so a newer app can add fields in a minor version;
//   - an attribute of a kind this app does not know is kept whole; its
//     values are kept as they are written;
//   - a value naming a state that does not exist is kept and ignored (an
//     older app may have removed the state while keeping this list);
//   - a "groups" or "states" state attribute, a value naming no state
//     attribute, a value that does not fit, or two values of one state
//     and attribute with the same start: the file is refused with the
//     reason (StateAttributeRules.cs).
//
// OLDER APPS: an app of format 1.17 keeps "stateAttributes" and
// "stateValues" as unknown top-level fields and writes both back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the state attributes and the states' values (see the file header).</summary>
internal static class StateAttributesJson
{
    private const string StateField = "state";
    private const string AttributeField = "attribute";
    private const string From = "from";
    private const string ValueField = "value";

    private static readonly string[] KnownInValue = { StateField, AttributeField, From, ValueField };

    /// <summary>Reads the "stateAttributes" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (a group family or states kind is one).</param>
    /// <returns>The attributes.</returns>
    public static List<AttributeDefinition> ReadAttributes(JsonFieldReader top, List<string> problems)
    {
        List<AttributeDefinition> attributes = AttributesJson.ReadDefinitions(top, FieldNames.StateAttributes, problems);
        foreach (AttributeDefinition attribute in attributes)
        {
            if (!CharacterAttributeRules.IsAllowedKind(attribute.Kind))
            {
                problems.Add(FieldNames.StateAttributes + ": '" + attribute.Name + "' is of the kind \"" + AttributesJson.KindName(attribute.Kind)
                    + "\"; only category, number, text and yesNo can describe states");
            }
        }

        return attributes;
    }

    /// <summary>Writes the "stateAttributes" and "stateValues" lists (each left out when empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The book holding the state attributes and values.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        AttributesJson.WriteDefinitions(writer, FieldNames.StateAttributes, book.StateAttributes);
        if (book.StateValues.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.StateValues);
        foreach (StateValue entry in book.StateValues)
        {
            writer.WriteStartObject();
            writer.WriteString(StateField, entry.StateId);
            writer.WriteString(AttributeField, entry.AttributeId);
            if (entry.From != null)
            {
                writer.WriteNumber(From, entry.From.Value);
            }

            writer.WritePropertyName(ValueField);
            ProvinceValuesJson.WriteValue(writer, entry.Value);
            MapJsonWriter.WriteExtras(writer, entry.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>Reads the "stateValues" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="attributes">The state attributes, by ID.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The values read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<StateValue> ReadValues(JsonFieldReader top, Dictionary<string, AttributeDefinition> attributes, List<string> problems)
    {
        List<StateValue> values = new List<StateValue>();
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.StateValues, problems))
        {
            StateValue? value = ReadValue(item, attributes, problems);
            if (value != null)
            {
                values.Add(value);
            }
        }

        return values;
    }

    private static StateValue? ReadValue(JsonFieldReader entry, Dictionary<string, AttributeDefinition> attributes, List<string> problems)
    {
        int before = problems.Count;
        string stateId = RequiredId(entry, StateField, problems);
        string attributeId = RequiredId(entry, AttributeField, problems);
        double? from = entry.Has(From) ? entry.Number(From) : null;
        if (problems.Count > before)
        {
            return null;
        }

        if (!attributes.TryGetValue(attributeId, out AttributeDefinition? attribute))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, AttributeField) + ": '" + attributeId + "' is not in \"" + FieldNames.StateAttributes + "\"");
            return null;
        }

        if (!entry.Has(ValueField))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, ValueField) + ": is missing");
            return null;
        }

        AttributeValue? value = ProvinceValuesJson.ReadValue(attribute, entry.Node(ValueField), JsonFieldReader.Join(entry.Path, ValueField), problems);
        if (value == null || problems.Count > before)
        {
            return null;
        }

        return new StateValue(stateId, attributeId, from, value) { Extras = entry.Extras(KnownInValue) };
    }

    // A required ID field ("state", "attribute"): a problem when missing, empty or not text.
    private static string RequiredId(JsonFieldReader entry, string name, List<string> problems)
    {
        if (!entry.Has(name))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, name) + ": is missing");
            return "";
        }

        return CharactersJson.ReadOptionalId(entry, name, problems) ?? "";
    }
}
