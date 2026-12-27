// CharactersJson.cs
//
// WHAT: reads and writes the optional "characters" and "marriages" lists at
// the top of a map file (format 1.13, subset 1.9). Example:
//   "characters": [
//     { "id": "ch-1", "name": "Robert", "sex": "male", "born": 1032, "bornText": "c. 1032",
//       "died": 1080, "notes": "The Wise" },
//     { "id": "ch-2", "name": "Adela", "sex": "female" },
//     { "id": "ch-3", "name": "Hugh", "father": "ch-1", "mother": "ch-2", "born": 1058,
//       "adoptiveParents": ["ch-4"], "outOfWedlock": true, "lineage": "ln-1",
//       "portrait": "portrait-3f9a0c1d2e4b.png" } ],
//   "marriages": [
//     { "id": "mg-1", "spouses": ["ch-1", "ch-2"], "married": 1055, "divorced": 1070,
//       "divorcedText": "around 1070" } ]
// Every field but "id" (and "spouses") is optional and written only when set,
// so a character with only a name takes one short line. Each list is left
// out when it is empty, so a map without characters is saved as before.
// "tags" (format 1.30) is a list of words: "tags": ["exiled", "north"].
// The "lineages" list (format 1.14) is in LineagesJson.cs, the "functions"
// and "holdings" lists (format 1.15) in FunctionsJson.cs, the
// "characterAttributes" list and each character's "values" (format 1.16)
// in CharacterAttributesJson.cs, the "stateAttributes" and "stateValues"
// lists (format 1.18) in StateAttributesJson.cs, the "relationKinds",
// "relations" and "leagues" lists (format 1.19) in RelationsJson.cs, the
// "flags" list (format 1.20) in FlagsJson.cs.
// "nickname" (format 1.35) is a text without quotation marks: "nickname":
// "The Bold" (the app adds the marks, CharacterNames.cs).
// "portrait" (format 1.29) is the plain file name of a picture beside the
// map file (written and read by subset 2.2, PictureFiles.cs). A name with a
// folder or of another kind is refused, so a map can never make the app
// read a file outside its own folder.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a character or a marriage are KEPT (Extras),
//     so a newer app can add fields (lineage, attributes) in a minor version;
//   - a word for "sex" this app does not know (a newer app's choice) is
//     kept unchanged, and the app shows "unknown" meanwhile; it is replaced
//     while the user picks a sex here (known limit: set back to "unknown",
//     the newer app's word comes back, since it stays with the character);
//   - a broken family (a parent who does not exist, someone who would be
//     their own ancestor) is a problem: the file is refused with the
//     reason, as for any broken file (CharacterRules, subset 1.9).
// Reading is in the other part of this class, CharactersJsonRead.cs.
//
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
internal static partial class CharactersJson
{
    private const string Nickname = "nickname";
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
    private const string LineageField = "lineage";
    private const string Portrait = "portrait";
    private const string Spouses = "spouses";
    private const string Married = "married";
    private const string MarriedText = "marriedText";
    private const string Divorced = "divorced";
    private const string DivorcedText = "divorcedText";

    private static readonly string[] KnownInCharacter =
    {
        FieldNames.Id, FieldNames.Name, Nickname, SexField, Born, BornText, Died, DiedText, Father, Mother, AdoptiveParents, OutOfWedlock, Notes, LineageField,
        CharacterAttributesJson.Values, Portrait, FieldNames.Tags,
    };

    private static readonly string[] KnownInMarriage = { FieldNames.Id, Spouses, Married, MarriedText, Divorced, DivorcedText };

    // The words written for each sex, in the order of the enum (Unknown is never written).
    private static readonly string[] SexWords = { "", "male", "female" };

    /// <summary>Writes the six lists (each left out when empty, see the file header).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The characters, marriages and lineages.</param>
    public static void Write(Utf8JsonWriter writer, CharacterBook book)
    {
        if (book.Characters.Count > 0)
        {
            writer.WriteStartArray(FieldNames.Characters);
            foreach (Character character in book.Characters)
            {
                WriteCharacter(writer, character);
            }

            writer.WriteEndArray();
        }

        LineagesJson.Write(writer, book.Lineages);
        FunctionsJson.Write(writer, book);
        ClaimsJson.Write(writer, book);
        CharacterAttributesJson.WriteAttributes(writer, book);
        StateAttributesJson.Write(writer, book);
        RelationsJson.Write(writer, book);
        FlagsJson.Write(writer, book);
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

        WriteOptionalText(writer, Nickname, character.Nickname.Length > 0 ? character.Nickname : null);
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
        WriteOptionalText(writer, LineageField, character.LineageId);
        WriteOptionalText(writer, Portrait, character.PortraitFileName);
        CharacterAttributesJson.WriteValues(writer, character);
        WriteTags(writer, character.Tags);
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

    // The tags of a person or a lineage (format 1.30), left out when there is none.
    internal static void WriteTags(Utf8JsonWriter writer, IReadOnlyList<string> tags)
    {
        if (tags.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Tags);
        foreach (string tag in tags)
        {
            writer.WriteStringValue(tag);
        }

        writer.WriteEndArray();
    }

    internal static void WriteDate(Utf8JsonWriter writer, string numberName, string textName, CharacterDate date)
    {
        if (date.Number != null)
        {
            writer.WriteNumber(numberName, date.Number.Value);
        }

        WriteOptionalText(writer, textName, date.Text.Length > 0 ? date.Text : null);
    }

    internal static void WriteOptionalText(Utf8JsonWriter writer, string name, string? text)
    {
        if (text != null)
        {
            writer.WriteString(name, text);
        }
    }
}
