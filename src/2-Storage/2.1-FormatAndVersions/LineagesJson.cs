// LineagesJson.cs
//
// WHAT: reads and writes the optional "lineages" list at the top of a map
// file (format 1.14, dynasties and houses, subset 1.9). Example:
//   "lineages": [
//     { "id": "ln-1", "name": "Capet", "label": "Dynasty", "colour": "#1565c0",
//       "founded": 987, "foundedText": "c. 987" },
//     { "id": "ln-2", "name": "Valois", "label": "House", "colour": "#2e7d32",
//       "parents": ["ln-1"], "rule": "mother", "notes": "A younger branch" },
//     { "id": "ln-3", "name": "Valois-Anjou", "colour": "#6a1b9a",
//       "parents": ["ln-2", "ln-4"], "rule": "higherRanked", "nameList": "Runian names" } ]
// "id" and "colour" are required; "parents" lists none, one or two older
// lineages; "rule" is left out for the usual rule (the father's). Each
// character names its lineage in its own "lineage" field (CharactersJson.cs).
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a lineage are KEPT (Extras), so a newer app
//     can add fields (a coat of arms) in a minor version;
//   - a word for "rule" this app does not know (a newer app's rule) is
//     kept unchanged, and the father's rule is used meanwhile; it is
//     replaced while the user picks the mother's or the higher-ranked
//     parent's rule here. Known limit (as for a character's "sex"): the
//     father's rule cannot replace it, since it is what the app already
//     shows; the newer word comes back when the father's rule is picked.
//   - a broken lineage (a parent that does not exist, a lineage that comes
//     from itself) refuses the file, with the reason (LineageRules).
//
// "nameList" (format 1.17, optional) names a list of names in the app's
// settings, used by the Generate buttons for the lineage's members.
//
// "tags" (format 1.30, optional) is a list of words.
//
// OLDER APPS: an app of format 1.13 keeps the "lineages" list as an
// unknown top-level field and each character's "lineage" as an unknown
// character field, and writes both back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the lineages of a map file (see the file header).</summary>
internal static class LineagesJson
{
    private const string Label = "label";
    private const string Parents = "parents";
    private const string RuleField = "rule";
    private const string Founded = "founded";
    private const string FoundedText = "foundedText";
    private const string Notes = "notes";

    private static readonly string[] KnownInLineage =
    {
        FieldNames.Id, FieldNames.Name, Label, FieldNames.Colour, Parents, RuleField, Founded, FoundedText, Notes, FieldNames.NameList, FieldNames.Tags,
    };

    // The words written for each rule, in the order of the enum ("father" is never written: it is the usual rule).
    private static readonly string[] RuleWords = { "father", "mother", "higherRanked" };

    /// <summary>Writes the list (nothing when there is no lineage).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="lineages">The lineages.</param>
    public static void Write(Utf8JsonWriter writer, IReadOnlyList<Lineage> lineages)
    {
        if (lineages.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Lineages);
        foreach (Lineage lineage in lineages)
        {
            WriteLineage(writer, lineage);
        }

        writer.WriteEndArray();
    }

    /// <summary>Reads one lineage of the list (problems are added for wrong fields).</summary>
    /// <param name="item">The lineage's object in the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The lineage, or null when it cannot be made (a problem was added then).</returns>
    public static Lineage? ReadLineage(JsonFieldReader item, List<string> problems)
    {
        string id = CharactersJson.RequiredId(item, problems);
        MapColour colour = AttributesJson.ReadColour(item, FieldNames.Colour, problems);
        List<string> parents = CharactersJson.ReadTexts(item, Parents, problems);
        if (parents.Count > 2)
        {
            problems.Add(JsonFieldReader.Join(item.Path, Parents) + ": lists at most two parent dynasties");
        }

        List<string> kept = new List<string>(KnownInLineage);
        LineageRule rule = LineageRule.Father;
        if (item.Has(RuleField))
        {
            int index = Array.IndexOf(RuleWords, item.Text(RuleField));
            if (index >= 0)
            {
                rule = (LineageRule)index;
            }
            else
            {
                kept.Remove(RuleField);  // a newer app's word: kept unchanged (see the file header)
            }
        }

        if (id.Length == 0)
        {
            return null;  // already a problem: the file is refused, nothing is lost
        }

        return new Lineage(id, CharactersJson.OptionalText(item, FieldNames.Name), colour)
        {
            Label = CharactersJson.OptionalText(item, Label),
            FirstParentId = parents.Count > 0 ? parents[0] : null,
            SecondParentId = parents.Count > 1 ? parents[1] : null,
            Rule = rule,
            Founded = CharactersJson.ReadDate(item, Founded, FoundedText),
            Notes = CharactersJson.OptionalText(item, Notes),
            NameList = CharactersJson.OptionalText(item, FieldNames.NameList),
            Tags = item.Has(FieldNames.Tags) ? AttributesJson.ReadTextList(item, FieldNames.Tags, problems) : new List<string>(),
            Extras = item.Extras(kept),
        };
    }

    private static void WriteLineage(Utf8JsonWriter writer, Lineage lineage)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, lineage.Id);
        CharactersJson.WriteOptionalText(writer, FieldNames.Name, lineage.Name.Length > 0 ? lineage.Name : null);
        CharactersJson.WriteOptionalText(writer, Label, lineage.Label.Length > 0 ? lineage.Label : null);
        writer.WriteString(FieldNames.Colour, lineage.Colour.ToHex());
        List<string> parents = lineage.ParentIds();
        if (parents.Count > 0)
        {
            writer.WriteStartArray(Parents);
            foreach (string parentId in parents)
            {
                writer.WriteStringValue(parentId);
            }

            writer.WriteEndArray();
        }

        if (lineage.Rule != LineageRule.Father)
        {
            writer.WriteString(RuleField, RuleWords[(int)lineage.Rule]);
        }

        CharactersJson.WriteDate(writer, Founded, FoundedText, lineage.Founded);
        CharactersJson.WriteOptionalText(writer, Notes, lineage.Notes.Length > 0 ? lineage.Notes : null);
        CharactersJson.WriteOptionalText(writer, FieldNames.NameList, lineage.NameList.Length > 0 ? lineage.NameList : null);  // 1.17
        CharactersJson.WriteTags(writer, lineage.Tags);  // 1.30
        foreach (KeyValuePair<string, string> field in lineage.Extras.All)
        {
            // A kept "rule" (a newer app's word) only while the usual rule is chosen here.
            if (field.Key == RuleField && lineage.Rule != LineageRule.Father)
            {
                continue;
            }

            writer.WritePropertyName(field.Key);
            writer.WriteRawValue(field.Value);
        }

        writer.WriteEndObject();
    }
}
