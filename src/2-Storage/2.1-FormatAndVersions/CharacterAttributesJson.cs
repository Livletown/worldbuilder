// CharacterAttributesJson.cs
//
// WHAT: reads and writes the character attributes (format 1.16, subset
// 1.9): the optional top-level "characterAttributes" list, laid out
// exactly like "attributes" (AttributesJson.cs), and each character's
// optional "values" list. Example:
//   "characterAttributes": [
//     { "id": "at-9", "name": "Religion", "kind": "category",
//       "choices": [ { "id": "cc-1", "name": "Pagan", "colour": "#8d6e63" },
//                    { "id": "cc-2", "name": "Catholic", "colour": "#fbc02d" } ] } ],
//   "characters": [
//     { "id": "ch-1", "name": "Robert",
//       "values": [ { "attribute": "at-9", "value": "cc-1" },
//                   { "attribute": "at-9", "from": 1080, "value": "cc-2" } ] } ]
// "from" is left out for "from the start". A value is written as for a
// province (ProvinceValuesJson.WriteValue): a choice's ID, a number, a
// text, true or false.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside an attribute, a choice or a value are KEPT,
//     so a newer app can add fields in a minor version;
//   - an attribute of a kind this app does not know is kept whole; its
//     values are kept as they are written;
//   - a "groups" or "states" character attribute, a value naming no
//     character attribute, a value that does not fit, or two values of
//     one attribute with the same start: the file is refused with the
//     reason (CharacterAttributeRules.cs).
//
// OLDER APPS: an app of format 1.15 keeps "characterAttributes" as an
// unknown top-level field and each "values" as an unknown field of its
// character, and writes both back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the character attributes and the characters' values (see the file header).</summary>
internal static class CharacterAttributesJson
{
    /// <summary>A character's list of dated values: "values".</summary>
    public const string Values = "values";

    private const string AttributeField = "attribute";
    private const string From = "from";
    private const string ValueField = "value";

    private static readonly string[] KnownInValue = { AttributeField, From, ValueField };

    /// <summary>Reads the "characterAttributes" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (a group family or states kind is one).</param>
    /// <returns>The attributes.</returns>
    public static List<AttributeDefinition> ReadAttributes(JsonFieldReader top, List<string> problems)
    {
        List<AttributeDefinition> attributes = AttributesJson.ReadDefinitions(top, FieldNames.CharacterAttributes, problems);
        foreach (AttributeDefinition attribute in attributes)
        {
            if (!CharacterAttributeRules.IsAllowedKind(attribute.Kind))
            {
                problems.Add(FieldNames.CharacterAttributes + ": '" + attribute.Name + "' is of the kind \"" + AttributesJson.KindName(attribute.Kind)
                    + "\"; only category, number, text and yesNo can describe people");
            }
        }

        return attributes;
    }

    /// <summary>Writes the "characterAttributes" list (nothing when there is none).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The characters and their attributes.</param>
    public static void WriteAttributes(Utf8JsonWriter writer, CharacterBook book)
    {
        AttributesJson.WriteDefinitions(writer, FieldNames.CharacterAttributes, book.CharacterAttributes);
    }

    /// <summary>Writes a character's "values" list (nothing when they have none).</summary>
    /// <param name="writer">The JSON writer, inside the character's object.</param>
    /// <param name="character">The character.</param>
    public static void WriteValues(Utf8JsonWriter writer, Character character)
    {
        if (character.Values.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(Values);
        foreach (CharacterValue entry in character.Values)
        {
            writer.WriteStartObject();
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

    /// <summary>Reads a character's "values" list (empty when absent).</summary>
    /// <param name="item">The character's object.</param>
    /// <param name="attributes">The character attributes, by ID.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The values read (wrong ones are left out; problems say why, so the file is refused).</returns>
    public static List<CharacterValue> ReadValues(JsonFieldReader item, Dictionary<string, AttributeDefinition> attributes, List<string> problems)
    {
        List<CharacterValue> values = new List<CharacterValue>();
        if (!item.Has(Values))
        {
            return values;
        }

        JsonArray list = item.List(Values);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(item.Path, Values) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            CharacterValue? value = ReadValue(new JsonFieldReader(node.AsObject(), path, problems), attributes, problems);
            if (value != null)
            {
                values.Add(value);
            }
        }

        return values;
    }

    private static CharacterValue? ReadValue(JsonFieldReader entry, Dictionary<string, AttributeDefinition> attributes, List<string> problems)
    {
        int before = problems.Count;
        string attributeId = entry.Text(AttributeField);
        double? from = entry.Has(From) ? entry.Number(From) : null;
        if (problems.Count > before)
        {
            return null;
        }

        if (!attributes.TryGetValue(attributeId, out AttributeDefinition? attribute))
        {
            problems.Add(JsonFieldReader.Join(entry.Path, AttributeField) + ": '" + attributeId + "' is not in \"" + FieldNames.CharacterAttributes + "\"");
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

        return new CharacterValue(attributeId, from, value) { Extras = entry.Extras(KnownInValue) };
    }
}
