// AttributesJsonLists.cs
//
// WHAT: another part of the AttributesJson class ("partial class"): reads
// and writes a list of attribute definitions under any name. The map's
// "attributes" (provinces) and, since format 1.16, its
// "characterAttributes" (people, CharacterAttributesJson.cs) share the
// same layout, so one reader and one writer serve both. Kept apart so
// AttributesJson.cs stays short.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Storage.FormatAndVersions;

internal static partial class AttributesJson
{
    /// <summary>
    /// Reads a list of attribute definitions with any name: "attributes" for
    /// provinces, "characterAttributes" for people (format 1.16).
    /// </summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="listName">The list's name.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The attributes (empty when the list is absent; wrong ones are left out and problems say why).</returns>
    internal static List<AttributeDefinition> ReadDefinitions(JsonFieldReader top, string listName, List<string> problems)
    {
        List<AttributeDefinition> found = new List<AttributeDefinition>();
        if (!top.Has(listName))
        {
            return found;
        }

        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        JsonArray list = top.List(listName);
        for (int i = 0; i < list.Count; i++)
        {
            string path = listName + "[" + i + "]";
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

            if (!ids.Add(attribute.Id))
            {
                problems.Add(path + ": the ID '" + attribute.Id + "' is used by an earlier attribute.");
                continue;
            }

            found.Add(attribute);
        }

        return found;
    }

    /// <summary>Writes a list of attribute definitions with any name (nothing when it is empty).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="listName">The list's name ("attributes" or "characterAttributes").</param>
    /// <param name="attributes">The attributes.</param>
    internal static void WriteDefinitions(Utf8JsonWriter writer, string listName, IReadOnlyList<AttributeDefinition> attributes)
    {
        if (attributes.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(listName);
        foreach (AttributeDefinition attribute in attributes)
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
}
