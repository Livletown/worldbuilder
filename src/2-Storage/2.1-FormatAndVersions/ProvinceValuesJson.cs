// ProvinceValuesJson.cs
//
// WHAT: reads and writes the optional "values" of a province (format 1.2,
// step 7): one entry per attribute the province has a value for. Example:
//   "values": { "at-1": "ch-1", "at-2": 12000, "at-3": "Founded in 1066.", "at-4": true, "at-5": "gr-1" }
// The kind of each value depends on its attribute: a category gives its
// choice's ID (text), a number a number, a text attribute some text, a
// yes/no attribute true or false, a group family (format 1.3) the ID of the
// province's own (smallest) group, a States attribute (format 1.12) the ID
// of its own state. An attribute made by a newer app keeps
// its values raw and unchanged.
//
// WHY THE VALUES SIT INSIDE EACH PROVINCE: reading a province in the file
// then shows everything about it in one place. Writing only the provinces
// that exist also drops values of provinces that were removed.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes a province's "values" (see the file header).</summary>
internal static class ProvinceValuesJson
{
    /// <summary>Adds the values of every province to the book (see <see cref="Read"/>).</summary>
    /// <param name="book">The book with every attribute already read.</param>
    /// <param name="found">The "values" objects found in the provinces, in file order.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The book with the values added.</returns>
    public static AttributeBook ReadAll(AttributeBook book, List<FoundValues> found, List<string> problems)
    {
        AttributeBook result = book;
        foreach (FoundValues values in found)
        {
            result = Read(result, values.ProvinceId, values.Values, values.Path, problems);
        }

        return result;
    }

    /// <summary>Adds one province's values to the book; wrong values become problems and are left out.</summary>
    /// <param name="book">The book with every attribute already read.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="values">The province's "values" object.</param>
    /// <param name="path">Where the object is, for example "provinces[3].values".</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The book with the values added.</returns>
    public static AttributeBook Read(AttributeBook book, string provinceId, JsonObject values, string path, List<string> problems)
    {
        AttributeBook result = book;
        foreach (KeyValuePair<string, JsonNode?> entry in values)
        {
            string where = JsonFieldReader.Join(path, entry.Key);
            AttributeDefinition? attribute = book.Find(entry.Key);
            if (attribute == null)
            {
                problems.Add(where + ": no attribute has the ID '" + entry.Key + "'.");
                continue;
            }

            AttributeValue? value = ReadValue(attribute, entry.Value, where, problems);
            if (value != null)
            {
                result = result.WithValue(attribute.Id, provinceId, value);
            }
        }

        return result;
    }

    /// <summary>Writes a province's values in the attributes' order (nothing when it has none).</summary>
    /// <param name="writer">The JSON writer, inside the province's object.</param>
    /// <param name="book">The attributes and values.</param>
    /// <param name="provinceId">The province's ID.</param>
    public static void Write(Utf8JsonWriter writer, AttributeBook book, string provinceId)
    {
        bool started = false;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            AttributeValue? value = book.ValueOf(attribute.Id, provinceId);
            if (value == null)
            {
                continue;
            }

            if (!started)
            {
                writer.WriteStartObject(FieldNames.Values);
                started = true;
            }

            writer.WritePropertyName(attribute.Id);
            WriteValue(writer, value);
        }

        if (started)
        {
            writer.WriteEndObject();
        }
    }

    /// <summary>Writes one value (its form depends on its kind; see the file header).</summary>
    /// <param name="writer">The JSON writer, just after a property name.</param>
    /// <param name="value">The value.</param>
    internal static void WriteValue(Utf8JsonWriter writer, AttributeValue value)
    {
        switch (value.Kind)
        {
            case AttributeKind.Category:
            case AttributeKind.Groups:
            case AttributeKind.States:
                writer.WriteStringValue(value.ChoiceId);
                break;
            case AttributeKind.Number:
                writer.WriteNumberValue(value.Number);
                break;
            case AttributeKind.Text:
                writer.WriteStringValue(value.Text);
                break;
            case AttributeKind.YesNo:
                writer.WriteBooleanValue(value.Yes);
                break;
            default:
                writer.WriteRawValue(value.RawJson!);
                break;
        }
    }

    /// <summary>One value, checked against its attribute.</summary>
    /// <param name="attribute">The value's attribute.</param>
    /// <param name="node">The value as found in the file.</param>
    /// <param name="where">Its place in the file, for messages.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The value, or null (and a problem) when wrong.</returns>
    internal static AttributeValue? ReadValue(AttributeDefinition attribute, JsonNode? node, string where, List<string> problems)
    {
        JsonValueKind kind = node == null ? JsonValueKind.Null : node.GetValueKind();
        switch (attribute.Kind)
        {
            case AttributeKind.Category:
                string? choiceId = TextOf(node, kind);
                if (choiceId == null || attribute.FindChoice(choiceId) == null)
                {
                    problems.Add(where + ": must be the ID of one of the choices of '" + attribute.Name + "'.");
                    return null;
                }

                return AttributeValue.FromChoice(choiceId);
            case AttributeKind.Groups:
                string? groupId = TextOf(node, kind);
                if (groupId == null || attribute.FindGroup(groupId) == null)
                {
                    problems.Add(where + ": must be the ID of one of the groups of '" + attribute.Name + "'.");
                    return null;
                }

                return AttributeValue.FromGroup(groupId);
            case AttributeKind.States:
                string? stateId = TextOf(node, kind);
                if (stateId == null || attribute.FindState(stateId) == null)
                {
                    problems.Add(where + ": must be the ID of one of the states of '" + attribute.Name + "'.");
                    return null;
                }

                return AttributeValue.FromState(stateId);
            case AttributeKind.Number:
                if (kind != JsonValueKind.Number)
                {
                    problems.Add(where + ": must be a number");
                    return null;
                }

                return AttributeValue.FromNumber(JsonFieldReader.NumberFrom(node, where, problems));
            case AttributeKind.Text:
                string? text = TextOf(node, kind);
                if (text == null)
                {
                    problems.Add(where + ": must be text in quotes (with no broken \\u escape)");
                    return null;
                }

                return AttributeValue.FromText(text);
            case AttributeKind.YesNo:
                if (kind != JsonValueKind.True && kind != JsonValueKind.False)
                {
                    problems.Add(where + ": must be true or false");
                    return null;
                }

                return AttributeValue.FromYesNo(kind == JsonValueKind.True);
            default:
                string? raw = JsonFieldReader.RawTextOf(node, where, problems);
                return raw == null ? null : AttributeValue.Kept(raw);
        }
    }

    private static string? TextOf(JsonNode? node, JsonValueKind kind)
    {
        if (node == null || kind != JsonValueKind.String)
        {
            return null;
        }

        try
        {
            return node.GetValue<string>();
        }
        catch (System.InvalidOperationException)
        {
            // Half of a two-part character ("\ud800"): not real text.
            return null;
        }
    }
}

/// <summary>A province's "values" object, as found while reading the provinces (read once all attributes are known).</summary>
/// <param name="ProvinceId">The province's ID (since format 1.7 also a city's ID, see CityValuesJson.cs).</param>
/// <param name="Values">The "values" object.</param>
/// <param name="Path">Where it is in the file, for example "provinces[3].values".</param>
internal sealed record FoundValues(string ProvinceId, JsonObject Values, string Path);
