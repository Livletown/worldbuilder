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
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Storage.FormatAndVersions;

internal static partial class CharactersJson
{
    /// <summary>Reads the thirteen lists (lineages in LineagesJson.cs, functions and holdings in FunctionsJson.cs, claims in ClaimsJson.cs, character attributes in CharacterAttributesJson.cs, state attributes and values in StateAttributesJson.cs, relation kinds, relations and leagues in RelationsJson.cs, flags in FlagsJson.cs): an empty book when the file has none (problems are added for wrong fields).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The book of characters.</returns>
    public static CharacterBook Read(JsonFieldReader top, List<string> problems)
    {
        // The character attributes first (format 1.16): each character's values are checked against them.
        List<AttributeDefinition> attributes = CharacterAttributesJson.ReadAttributes(top, problems);
        Dictionary<string, AttributeDefinition> attributesById = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in attributes)
        {
            attributesById[attribute.Id] = attribute;
        }

        List<Character> characters = new List<Character>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Characters, problems))
        {
            characters.Add(ReadCharacter(item, attributesById, problems));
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

        List<Lineage> lineages = new List<Lineage>();
        foreach (JsonFieldReader item in Items(top, FieldNames.Lineages, problems))
        {
            Lineage? lineage = LineagesJson.ReadLineage(item, problems);
            if (lineage != null)
            {
                lineages.Add(lineage);
            }
        }

        List<StateFunction> functions = FunctionsJson.ReadFunctions(top, problems);
        List<Holding> holdings = FunctionsJson.ReadHoldings(top, problems);
        List<Claim> claims = ClaimsJson.Read(top, problems);  // format 1.38

        // The state attributes and the states' values (format 1.18).
        List<AttributeDefinition> stateAttributes = StateAttributesJson.ReadAttributes(top, problems);
        Dictionary<string, AttributeDefinition> stateAttributesById = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in stateAttributes)
        {
            stateAttributesById[attribute.Id] = attribute;
        }

        List<StateValue> stateValues = StateAttributesJson.ReadValues(top, stateAttributesById, problems);

        // The relations between states (format 1.19).
        List<RelationKind> relationKinds = RelationsJson.ReadKinds(top, problems);
        List<StateRelation> relations = RelationsJson.ReadRelations(top, problems);
        List<League> leagues = RelationsJson.ReadLeagues(top, problems);

        // The flags of states (format 1.20).
        List<StateFlag> flags = FlagsJson.Read(top, problems);
        int before = problems.Count;
        if (before > 0)
        {
            return CharacterBook.Empty;  // the file is refused anyway; avoid follow-on messages
        }

        // Each problem names the list it is about, so the user looks in the right place.
        foreach (string problem in CharacterRules.FindProblems(characters, marriages))
        {
            problems.Add(FieldNames.Characters + ": " + problem);
        }

        List<string> lineageProblems = new List<string>();
        LineageRules.AddProblems(characters, lineages, lineageProblems);
        foreach (string problem in lineageProblems)
        {
            problems.Add(FieldNames.Lineages + ": " + problem);
        }

        // The functions' rules and the holdings' rules, each named after its own list.
        List<string> functionProblems = new List<string>();
        FunctionRules.AddProblems(functions, new List<Holding>(), functionProblems);
        foreach (string problem in functionProblems)
        {
            problems.Add(FieldNames.Functions + ": " + problem);
        }

        List<string> holdingProblems = new List<string>();
        FunctionRules.AddProblems(new List<StateFunction>(), holdings, holdingProblems);
        foreach (string problem in holdingProblems)
        {
            problems.Add(FieldNames.Holdings + ": " + problem);
        }

        List<string> attributeProblems = new List<string>();
        CharacterAttributeRules.AddProblems(attributes, characters, attributeProblems);
        foreach (string problem in attributeProblems)
        {
            problems.Add(FieldNames.CharacterAttributes + ": " + problem);
        }

        // The state attributes' rules and the values' rules, each named after its own list.
        List<string> stateAttributeProblems = new List<string>();
        StateAttributeRules.AddAttributeProblems(stateAttributes, stateAttributeProblems);
        foreach (string problem in stateAttributeProblems)
        {
            problems.Add(FieldNames.StateAttributes + ": " + problem);
        }

        List<string> stateValueProblems = new List<string>();
        StateAttributeRules.AddValueProblems(stateAttributes, stateValues, stateValueProblems);
        foreach (string problem in stateValueProblems)
        {
            problems.Add(FieldNames.StateValues + ": " + problem);
        }

        RelationsJson.AddRuleProblems(relationKinds, relations, leagues, problems);
        FlagsJson.AddRuleProblems(flags, problems);
        ClaimsJson.AddRuleProblems(claims, problems);
        return problems.Count > before
            ? CharacterBook.Empty
            : new CharacterBook(characters, marriages, lineages, functions, holdings, attributes, stateAttributes, stateValues,
                relationKinds, relations, leagues, flags, claims);
    }

    private static Character ReadCharacter(JsonFieldReader item, Dictionary<string, AttributeDefinition> attributes, List<string> problems)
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
            Nickname = OptionalText(item, Nickname),
            Sex = sex,
            Birth = ReadDate(item, Born, BornText),
            Death = ReadDate(item, Died, DiedText),
            FatherId = item.Has(Father) ? item.Text(Father) : null,
            MotherId = item.Has(Mother) ? item.Text(Mother) : null,
            AdoptiveParentIds = ReadTexts(item, AdoptiveParents, problems),
            OutOfWedlock = item.Has(OutOfWedlock) && item.TrueOrFalse(OutOfWedlock),
            Notes = OptionalText(item, Notes),
            LineageId = ReadOptionalId(item, LineageField, problems),
            PortraitFileName = ReadPortrait(item, problems),
            Values = CharacterAttributesJson.ReadValues(item, attributes, problems),
            Tags = item.Has(FieldNames.Tags) ? AttributesJson.ReadTextList(item, FieldNames.Tags, problems) : new List<string>(),
            Extras = item.Extras(kept),
        };
    }

    // The portrait's file name, or null when there is none (or a wrong one: then a problem is added).
    private static string? ReadPortrait(JsonFieldReader item, List<string> problems)
    {
        if (!item.Has(Portrait))
        {
            return null;
        }

        int before = problems.Count;
        string name = item.Text(Portrait);
        if (problems.Count > before)
        {
            return null;  // not a text: already a problem
        }

        if (!CharacterPortrait.IsPortraitFileName(name))
        {
            problems.Add(JsonFieldReader.Join(item.Path, Portrait) + ": '" + name + "' is not a plain .png or .jpg file name (no folders allowed)");
            return null;
        }

        return name;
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

    internal static CharacterDate ReadDate(JsonFieldReader item, string numberName, string textName)
    {
        double? number = item.Has(numberName) ? item.Number(numberName) : null;
        return new CharacterDate(number, OptionalText(item, textName));
    }

    internal static string OptionalText(JsonFieldReader item, string name)
    {
        return item.Has(name) ? item.Text(name) : "";
    }

    // A list of texts (IDs); a missing list is empty.
    internal static List<string> ReadTexts(JsonFieldReader reader, string name, List<string> problems)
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
    internal static List<JsonFieldReader> Items(JsonFieldReader top, string listName, List<string> problems)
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

    // An optional ID field (a character's "lineage"): null when missing; a
    // problem when it is empty or not text.
    internal static string? ReadOptionalId(JsonFieldReader item, string name, List<string> problems)
    {
        if (!item.Has(name))
        {
            return null;
        }

        int before = problems.Count;
        string id = item.Text(name);
        if (id.Length == 0)
        {
            if (problems.Count == before)
            {
                problems.Add(JsonFieldReader.Join(item.Path, name) + ": must be an ID in quotes, not empty");
            }

            return null;
        }

        return id;
    }

    // The "id" field: a problem when missing, not text, or empty ("" is returned then).
    internal static string RequiredId(JsonFieldReader item, List<string> problems)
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
