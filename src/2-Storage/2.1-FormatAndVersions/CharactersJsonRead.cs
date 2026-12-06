// CharactersJsonRead.cs
//
// WHAT: the reading part of CharactersJson ("partial class"): the
// "characters" and "marriages" lists of a map file (format 1.13), turned
// into a book of characters. Every wrong field becomes a problem with its
// place in the file ("characters[2].father: ..."), never a crash; a file
// with problems is refused, so nothing is silently dropped or changed.
// The layout and the rules are in the header of CharactersJson.cs.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

internal static partial class CharactersJson
{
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

    private static Character ReadCharacter(JsonFieldReader item, List<string> problems)
    {
        string id = RequiredId(item, problems);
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
        string id = RequiredId(item, problems);
        List<string> spouses = ReadTexts(item, Spouses, problems);
        if (!item.Has(Spouses) || spouses.Count != 2)
        {
            problems.Add(JsonFieldReader.Join(item.Path, Spouses) + ": must list exactly two character IDs");
            return null;
        }

        if (id.Length == 0)
        {
            return null;  // already a problem: the file is refused, nothing is lost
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

    // The "id" field: a problem when missing, not text, or empty ("" is returned then).
    private static string RequiredId(JsonFieldReader item, List<string> problems)
    {
        bool present = item.Has(FieldNames.Id);
        string id = item.Text(FieldNames.Id);
        if (present && id.Length == 0)
        {
            problems.Add(JsonFieldReader.Join(item.Path, FieldNames.Id) + ": must not be empty");
        }

        return id;
    }
}
