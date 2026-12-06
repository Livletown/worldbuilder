// AttributesJson.cs
//
// WHAT: reads and writes the optional "attributes" list at the top of a map
// file (format 1.2, step 7): the attributes the user created. Example:
//   "attributes": [
//     { "id": "at-1", "name": "Culture", "kind": "category",
//       "choices": [ { "id": "ch-1", "name": "Breton", "colour": "#3a7bd5" } ] },
//     { "id": "at-2", "name": "Population", "kind": "number",
//       "low": 0, "high": 100000, "lowColour": "#ffffff", "highColour": "#1b5e20" },
//     { "id": "at-3", "name": "Notes", "kind": "text" },
//     { "id": "at-4", "name": "Coastal", "kind": "yesNo",
//       "yesColour": "#3c8d4f", "noColour": "#c9cfd6" },
//     { "id": "at-5", "name": "Geography", "kind": "groups", (format 1.3)
//       "levels": [ ... ], "groups": [ ... ] },   (AttributesJsonGroups.cs)
//     { "id": "at-6", "name": "States", "kind": "states", (format 1.12)
//       "linkKinds": [ ... ], "states": [ ... ] } ]   (AttributesJsonStates.cs)
// The provinces' values are in each province (ProvinceValuesJson.cs).
//
// WHY A SEPARATE FILE: MapJsonReader and MapJsonWriter are near the
// 300-line limit; this keeps everything about attributes in one place.
//
// NEWER APPS: an attribute whose "kind" this app does not know (for example
// "link", one day) is kept as it is, raw, and written back unchanged. The
// price: a typing mistake such as "Category" (capital C) is also taken for
// a newer kind, so that attribute is kept but not shown. Unknown
// fields in an attribute or a choice are kept as extra fields. So friends
// with different app versions never lose each other's attributes.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the "attributes" list of a map file (see the file header).</summary>
internal static partial class AttributesJson
{
    /// <summary>Reads the list; an absent list gives an empty book.</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>A book with the attributes and no values yet (wrong attributes are left out; problems say why).</returns>
    public static AttributeBook Read(JsonFieldReader top, List<string> problems)
    {
        AttributeBook book = AttributeBook.Empty;
        if (!top.Has(FieldNames.Attributes))
        {
            return book;
        }

        JsonArray list = top.List(FieldNames.Attributes);
        for (int i = 0; i < list.Count; i++)
        {
            string path = FieldNames.Attributes + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            AttributeDefinition? attribute = ReadOne(new JsonFieldReader(node.AsObject(), path, problems), problems);
            if (attribute == null)
            {
                continue;
            }

            if (book.Find(attribute.Id) != null)
            {
                problems.Add(path + ": the ID '" + attribute.Id + "' is used by an earlier attribute.");
                continue;
            }

            book = book.WithNewAttribute(attribute);
        }

        return book;
    }

    /// <summary>Writes the list (nothing when the map has no attribute, so such files look as before).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The attributes.</param>
    public static void Write(Utf8JsonWriter writer, AttributeBook book)
    {
        if (book.Attributes.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Attributes);
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp)
            {
                writer.WriteRawValue(attribute.RawJson!);
                continue;
            }

            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, attribute.Id);
            writer.WriteString(FieldNames.Name, attribute.Name);
            writer.WriteString(FieldNames.Kind, KindName(attribute.Kind));
            WriteKindFields(writer, attribute);
            WriteLabels(writer, attribute.Tags, attribute.Hidden);
            MapJsonWriter.WriteExtras(writer, attribute.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    /// <summary>The name of a kind in files: "category", "number", "text", "yesNo" or "groups".</summary>
    /// <param name="kind">A kind this app knows.</param>
    /// <returns>Its name.</returns>
    public static string KindName(AttributeKind kind)
    {
        switch (kind)
        {
            case AttributeKind.Category:
                return FieldNames.KindCategory;
            case AttributeKind.Number:
                return FieldNames.KindNumber;
            case AttributeKind.Text:
                return FieldNames.KindText;
            case AttributeKind.YesNo:
                return FieldNames.KindYesNo;
            case AttributeKind.Groups:
                return FieldNames.KindGroups;
            case AttributeKind.States:
                return FieldNames.KindStates;
            default:
                throw new ArgumentException("A kind from a newer app has no name here.", nameof(kind));
        }
    }

    private static void WriteKindFields(Utf8JsonWriter writer, AttributeDefinition attribute)
    {
        if (attribute.Kind == AttributeKind.Category)
        {
            writer.WriteStartArray(FieldNames.Choices);
            foreach (CategoryChoice choice in attribute.Choices)
            {
                writer.WriteStartObject();
                writer.WriteString(FieldNames.Id, choice.Id);
                writer.WriteString(FieldNames.Name, choice.Name);
                writer.WriteString(FieldNames.Colour, choice.Colour.ToHex());
                if (choice.Favourite)
                {
                    writer.WriteBoolean(FieldNames.Favourite, true);  // 1.11, written only when set
                }

                MapJsonWriter.WriteExtras(writer, choice.Extras);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }
        else if (attribute.Kind == AttributeKind.Number)
        {
            NumberScale scale = attribute.Scale!;
            writer.WriteNumber(FieldNames.Low, scale.Low);
            writer.WriteNumber(FieldNames.High, scale.High);
            writer.WriteString(FieldNames.LowColour, scale.LowColour.ToHex());
            writer.WriteString(FieldNames.HighColour, scale.HighColour.ToHex());
        }
        else if (attribute.Kind == AttributeKind.YesNo)
        {
            writer.WriteString(FieldNames.YesColour, attribute.YesColour.ToHex());
            writer.WriteString(FieldNames.NoColour, attribute.NoColour.ToHex());
        }
        else if (attribute.Kind == AttributeKind.Groups)
        {
            WriteFamily(writer, attribute);
        }
        else if (attribute.Kind == AttributeKind.States)
        {
            WriteStates(writer, attribute);  // AttributesJsonStates.cs
        }
    }

    // Reads one attribute, or returns null when it has problems.
    private static AttributeDefinition? ReadOne(JsonFieldReader item, List<string> problems)
    {
        int problemsBefore = problems.Count;
        string id = item.Text(FieldNames.Id);
        string name = item.Text(FieldNames.Name);
        string kind = item.Text(FieldNames.Kind);
        if (problems.Count > problemsBefore)
        {
            return null;
        }

        if (kind != FieldNames.KindCategory && kind != FieldNames.KindNumber && kind != FieldNames.KindText
            && kind != FieldNames.KindYesNo && kind != FieldNames.KindGroups && kind != FieldNames.KindStates)
        {
            // A kind from a newer app: kept whole and unchanged (file header).
            string? raw = item.WholeRawText();
            return raw == null ? null : AttributeDefinition.KeepFromNewerApp(id, name, raw);
        }

        RefuseFieldsOfOtherKinds(item, kind, problems);
        ExtraFields extras = item.Extras(FieldNames.KnownInAttribute);
        AttributeDefinition? attribute = null;
        if (kind == FieldNames.KindCategory)
        {
            attribute = AttributeDefinition.MakeCategory(id, name, ReadChoices(item, problems), extras);
        }
        else if (kind == FieldNames.KindNumber)
        {
            attribute = ReadNumberAttribute(item, id, name, extras, problems);
        }
        else if (kind == FieldNames.KindText)
        {
            attribute = AttributeDefinition.MakeText(id, name, extras);
        }
        else if (kind == FieldNames.KindGroups)
        {
            attribute = ReadFamily(item, id, name, extras, problems);
        }
        else if (kind == FieldNames.KindStates)
        {
            attribute = ReadStates(item, id, name, extras, problems);
        }
        else
        {
            MapColour yes = ReadColour(item, FieldNames.YesColour, problems);
            MapColour no = ReadColour(item, FieldNames.NoColour, problems);
            attribute = AttributeDefinition.MakeYesNo(id, name, yes, no, extras);
        }

        // Tags and "hidden" (format 1.11), for every kind.
        List<string> tags = item.Has(FieldNames.Tags) ? ReadTextList(item, FieldNames.Tags, problems) : new List<string>();
        bool hidden = item.Has(FieldNames.Hidden) && item.TrueOrFalse(FieldNames.Hidden);
        if (attribute != null && (tags.Count > 0 || hidden))
        {
            attribute = attribute.WithLabels(tags, hidden);
        }

        return problems.Count > problemsBefore ? null : attribute;
    }

    // A number attribute: its scale (low, high and their colours).
    private static AttributeDefinition? ReadNumberAttribute(JsonFieldReader item, string id, string name, ExtraFields extras, List<string> problems)
    {
        double low = item.Number(FieldNames.Low);
        double high = item.Number(FieldNames.High);
        MapColour lowColour = ReadColour(item, FieldNames.LowColour, problems);
        MapColour highColour = ReadColour(item, FieldNames.HighColour, problems);
        if (!NumberScale.IsValid(low, high))
        {
            problems.Add(item.Path + ": \"high\" must be above \"low\" (and not too far from it).");
            return null;
        }

        return AttributeDefinition.MakeNumber(id, name, new NumberScale(low, high, lowColour, highColour), extras);
    }

    private static List<CategoryChoice> ReadChoices(JsonFieldReader item, List<string> problems)
    {
        List<CategoryChoice> choices = new List<CategoryChoice>();
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        JsonArray list = item.List(FieldNames.Choices);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(item.Path, FieldNames.Choices) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            JsonFieldReader choice = new JsonFieldReader(node.AsObject(), path, problems);
            string id = choice.Text(FieldNames.Id);
            string name = choice.Text(FieldNames.Name);
            MapColour colour = ReadColour(choice, FieldNames.Colour, problems);
            ExtraFields extras = choice.Extras(FieldNames.KnownInChoice);
            bool favourite = choice.Has(FieldNames.Favourite) && choice.TrueOrFalse(FieldNames.Favourite);
            if (!ids.Add(id))
            {
                problems.Add(path + ": the ID '" + id + "' is used by an earlier choice of this attribute.");
                continue;
            }

            choices.Add(new CategoryChoice(id, name, colour, extras, favourite));
        }

        return choices;
    }

    internal static MapColour ReadColour(JsonFieldReader item, string name, List<string> problems)
    {
        int problemsBefore = problems.Count;
        string text = item.Text(name);
        if (MapColour.TryParse(text, out MapColour colour))
        {
            return colour;
        }

        // Only one message per field: Text has already reported a missing
        // field or one that is not text.
        if (problems.Count == problemsBefore)
        {
            problems.Add(JsonFieldReader.Join(item.Path, name) + ": '" + text + "' is not a colour like \"#3a7bd5\".");
        }

        return colour;
    }
}
