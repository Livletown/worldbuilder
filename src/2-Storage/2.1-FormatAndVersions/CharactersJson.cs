// CharactersJson.cs
//
// WHAT: reads and writes the optional "characters" and "marriages" lists at
// the top of a map file (format 1.13, subset 1.9). Example:
//   "characters": [
//     { "id": "ch-1", "name": "Robert", "sex": "male", "born": 1032, "bornText": "c. 1032",
//       "died": 1080, "notes": "The Wise" },
//     { "id": "ch-2", "name": "Adela", "sex": "female" },
//     { "id": "ch-3", "name": "Hugh", "father": "ch-1", "mother": "ch-2", "born": 1058,
//       "adoptiveParents": ["ch-4"], "outOfWedlock": true } ],
//   "marriages": [
//     { "id": "mg-1", "spouses": ["ch-1", "ch-2"], "married": 1055, "divorced": 1070,
//       "divorcedText": "around 1070" } ]
// Every field but "id" (and "spouses") is optional and written only when set,
// so a character with only a name takes one short line. Both lists are
// left out when the map has no character, so such a map is saved as before.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a character or a marriage are KEPT (Extras),
//     so a newer app can add fields (lineage, attributes) in a minor version;
//   - a word for "sex" this app does not know (a newer app's choice) is
//     kept unchanged, and the app shows "unknown" meanwhile; it is replaced
//     only if the user picks a sex here;
//   - a broken family (a parent who does not exist, someone who would be
//     their own ancestor) is a problem: the file is refused with the
//     reason, as for any broken file (CharacterRules, subset 1.9).
// OLDER APPS: an app of format 1.12 does not know the two lists; it keeps
// them as unknown top-level fields and writes them back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the characters and marriages of a map file (see the file header).</summary>
internal static class CharactersJson
{
    private const string SexField = "sex";
    private const string Born = "born";
    private const string BornText = "bornText";
    private const string Died = "died";
    private const string DiedText = "diedText";
    private const string Father = "father";
    private const string Mother = "mother";
    private const string AdoptiveParents = "adoptiveParents";
    private const string OutOfWedlock = "outOfWedlock";
    private const string Notes = "notes";
    private const string Spouses = "spouses";
    private const string Married = "married";
    private const string MarriedText = "marriedText";
    private const string Divorced = "divorced";
    private const string DivorcedText = "divorcedText";

    private static readonly string[] KnownInCharacter =
    {
        FieldNames.Id, FieldNames.Name, SexField, Born, BornText, Died, DiedText, Father, Mother, AdoptiveParents, OutOfWedlock, Notes,
    };

    private static readonly string[] KnownInMarriage = { FieldNames.Id, Spouses, Married, MarriedText, Divorced, DivorcedText };

    // The words written for each sex, in the order of the enum (Unknown is never written).
    private static readonly string[] SexWords = { "", "male", "female" };

    /// <summary>Reads both lists: an empty book when the file has none (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The book of characters.</returns>
    public static CharacterBook Read(JsonFieldReader top, List<string> problems)
    {
        List<Character> characters = new List<Character>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Characters, problems))
        {
            characters.Add(ReadCharacter(item, problems));
        }

        List<Marriage> marriages = new List<Marriage>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Marriages, problems))
        {
            Marriage? marriage = ReadMarriage(item, problems);
            if (marriage != null)
            {
                marriages.Add(marriage);
            }
        }

        int before = problems.Count;
        if (before > 0)
        {
            return CharacterBook.Empty;  // the file is refused anyway; avoid follow-on messages
        }

        foreach (string problem in CharacterRules.FindProblems(characters, marriages))
        {
            problems.Add(FieldNames.Characters + ": " + problem);
        }

        return problems.Count > before ? CharacterBook.Empty : new CharacterBook(characters, marriages);
    }

    /// <summary>Writes both lists (nothing when the book is empty, see the file header).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The characters and marriages.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.IsEmpty)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Characters);
        foreach (Character character in book.Characters)
        {
            WriteCharacter(writer, character);
        }

        writer.WriteEndArray();
        if (book.Marriages.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Marriages);
        foreach (Marriage marriage in book.Marriages)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, marriage.Id);
            writer.WriteStartArray(Spouses);
            writer.WriteStringValue(marriage.FirstId);
            writer.WriteStringValue(marriage.SecondId);
            writer.WriteEndArray();
            WriteDate(writer, Married, MarriedText, marriage.Married);
            WriteDate(writer, Divorced, DivorcedText, marriage.Divorced);
            MapJsonWriter.WriteExtras(writer, marriage.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteCharacter(Utf8JsonWriter writer, Character character)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, character.Id);
        if (character.Name.Length > 0)
        {
            writer.WriteString(FieldNames.Name, character.Name);
        }

        if (character.Sex != Sex.Unknown)
        {
            writer.WriteString(SexField, SexWords[(int)character.Sex]);
        }

        WriteDate(writer, Born, BornText, character.Birth);
        WriteDate(writer, Died, DiedText, character.Death);
        WriteOptionalText(writer, Father, character.FatherId);
        WriteOptionalText(writer, Mother, character.MotherId);
        if (character.AdoptiveParentIds.Count > 0)
        {
            writer.WriteStartArray(AdoptiveParents);
            foreach (string parentId in character.AdoptiveParentIds)
            {
                writer.WriteStringValue(parentId);
            }

            writer.WriteEndArray();
        }

        if (character.OutOfWedlock)
        {
            writer.WriteBoolean(OutOfWedlock, true);
        }

        WriteOptionalText(writer, Notes, character.Notes.Length > 0 ? character.Notes : null);
        WriteKeptFields(writer, character);
        writer.WriteEndObject();
    }

    // The kept fields; a kept "sex" (a newer app's word) only while no sex is chosen here.
    private static void WriteKeptFields(Utf8JsonWriter writer, Character character)
    {
        foreach (KeyValuePair<string, string> field in character.Extras.All)
        {
            if (field.Key == SexField && character.Sex != Sex.Unknown)
            {
                continue;
            }

            writer.WritePropertyName(field.Key);
            writer.WriteRawValue(field.Value);
        }
    }

    private static void WriteDate(Utf8JsonWriter writer, string numberName, string textName, CharacterDate date)
    {
        if (date.Number != null)
        {
            writer.WriteNumber(numberName, date.Number.Value);
        }

        WriteOptionalText(writer, textName, date.Text.Length > 0 ? date.Text : null);
    }

    private static void WriteOptionalText(Utf8JsonWriter writer, string name, string? text)
    {
        if (text != null)
        {
            writer.WriteString(name, text);
        }
    }

    private static Character ReadCharacter(JsonFieldReader item, List<string> problems)
    {
        string id = item.Text(FieldNames.Id);
        List<string> kept = new List<string>(KnownInCharacter);
        Sex sex = Sex.Unknown;
        if (item.Has(SexField))
        {
            int index = Array.IndexOf(SexWords, item.Text(SexField));
            if (index > 0)
            {
                sex = (Sex)index;
            }
            else
            {
                kept.Remove(SexField);  // a newer app's word: kept unchanged (see the file header)
            }
        }

        return new Character(id.Length > 0 ? id : "?", OptionalText(item, FieldNames.Name))
        {
            Sex = sex,
            Birth = ReadDate(item, Born, BornText),
            Death = ReadDate(item, Died, DiedText),
            FatherId = item.Has(Father) ? item.Text(Father) : null,
            MotherId = item.Has(Mother) ? item.Text(Mother) : null,
            AdoptiveParentIds = ReadTexts(item, AdoptiveParents, problems),
            OutOfWedlock = item.Has(OutOfWedlock) && item.TrueOrFalse(OutOfWedlock),
            Notes = OptionalText(item, Notes),
            Extras = item.Extras(kept),
        };
    }

    private static Marriage? ReadMarriage(JsonFieldReader item, List<string> problems)
    {
        string id = item.Text(FieldNames.Id);
        List<string> spouses = ReadTexts(item, Spouses, problems);
        if (!item.Has(Spouses) || spouses.Count != 2)
        {
            problems.Add(JsonFieldReader.Join(item.Path, Spouses) + ": must list exactly two character IDs");
            return null;
        }

        if (id.Length == 0 || spouses[0].Length == 0 || spouses[1].Length == 0)
        {
            return null;  // the empty ID is already a problem (or reported just below)
        }

        return new Marriage(id, spouses[0], spouses[1])
        {
            Married = ReadDate(item, Married, MarriedText),
            Divorced = ReadDate(item, Divorced, DivorcedText),
            Extras = item.Extras(KnownInMarriage),
        };
    }

    private static CharacterDate ReadDate(JsonFieldReader item, string numberName, string textName)
    {
        double? number = item.Has(numberName) ? item.Number(numberName) : null;
        return new CharacterDate(number, OptionalText(item, textName));
    }

    private static string OptionalText(JsonFieldReader item, string name)
    {
        return item.Has(name) ? item.Text(name) : "";
    }

    // A list of texts (IDs); a missing list is empty.
    private static List<string> ReadTexts(JsonFieldReader reader, string name, List<string> problems)
    {
        List<string> texts = new List<string>();
        if (!reader.Has(name))
        {
            return texts;
        }

        JsonArray list = reader.List(name);
        for (int i = 0; i < list.Count; i++)
        {
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.String || node.GetValue<string>().Length == 0)
            {
                problems.Add(JsonFieldReader.Join(reader.Path, name) + "[" + i + "]: must be an ID in quotes");
                continue;
            }

            texts.Add(node.GetValue<string>());
        }

        return texts;
    }

    // The objects of an optional list at the top of the file.
    private static List<JsonFieldReader> Items(JsonFieldReader top, string listName, List<string> problems)
    {
        List<JsonFieldReader> items = new List<JsonFieldReader>();
        if (!top.Has(listName))
        {
            return items;
        }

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

            items.Add(new JsonFieldReader(node.AsObject(), path, problems));
        }

        return items;
    }
}
