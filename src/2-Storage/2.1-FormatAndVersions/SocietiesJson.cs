// SocietiesJson.cs
//
// WHAT: writes the countries of the election simulator (format 1.37, subset
// 1.18): the optional top-level "societies" list. docs/file-format.md, section
// 2.23, shows a whole example. Reading them: SocietiesJsonRead.cs and
// SocietiesJsonLaws.cs.
//
// WHAT IS NOT WRITTEN: the histories. They are worked out again from these
// settings, and always come out the same.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md):
//   - unknown fields of a country, trait, value, party, event, election and law
//     are KEPT;
//   - a country that uses a word, a kind of block or simulation rules this app
//     does not know is kept WHOLE and unchanged, but not shown: simulating only
//     the half that is understood would give wrong results;
//   - IDs of things that are gone (a state, an office, a trait) are kept.
//
// OLDER APPS: an app of format 1.36 keeps "societies" as an unknown top-level
// field and writes it back unchanged.

using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the countries of the election simulator (see the file header).</summary>
internal static partial class SocietiesJson
{
    // The fields. Those of other parts of the file are in FieldNames.
    private const string State = "state";
    private const string Start = "start";
    private const string End = "end";
    private const string CycleYears = "cycleYears";
    private const string People = "people";
    private const string GroupSize = "groupSize";
    private const string Growth = "growth";
    private const string Traits = "traits";
    private const string Parties = "parties";
    private const string Leanings = "leanings";
    private const string Turnout = "turnout";
    private const string Swings = "swings";
    private const string Surprises = "surprises";
    private const string WearOfPower = "wearOfPower";
    private const string LocalDifferences = "localDifferences";
    private const string Events = "events";
    private const string Institutes = "institutes";
    private const string PollSample = "pollSample";
    private const string PollSlant = "pollSlant";
    private const string Elections = "elections";
    private const string Seed = "seed";
    private const string Rules = "rules";
    private const string Change = "change";
    private const string StartsVaryWith = "startsVaryWith";
    private const string Starts = "starts";
    private const string MovesVaryWith = "movesVaryWith";
    private const string Moves = "moves";
    private const string Pull = "pull";
    private const string Attribute = "attribute";
    private const string Years = "years";
    private const string ShortName = "shortName";  // format 1.40
    private const string Replaces = "replaces";    // format 1.40
    private const string Notes = "notes";          // format 1.40
    private const string LuckOf = "luckOf";        // format 1.40
    private const string Dated = "dated";          // format 1.43
    private const string Numbers = "numbers";      // format 1.43
    private const string From = "from";
    private const string Until = "until";
    private const string Year = "year";
    private const string PartyField = "party";
    private const string Strength = "strength";
    private const string OnlyTrait = "onlyTrait";
    private const string OnlyValue = "onlyValue";

    // The words of a trait's change, in the order of TraitChange.
    private static readonly string[] ChangeWords = { "never", "byChance", "ages" };

    private static readonly string[] KnownInSociety =
    {
        FieldNames.Id, FieldNames.Name, State, Start, End, CycleYears, People, GroupSize, Growth, Traits, Parties, Leanings, Turnout, Swings,
        Surprises, WearOfPower, LocalDifferences, Events, Institutes, PollSample, PollSlant, Elections, Dated, Seed, Rules,
    };

    private static readonly string[] KnownInTrait = { FieldNames.Id, FieldNames.Name, Change, FieldNames.Values, StartsVaryWith, Starts, MovesVaryWith, Moves, Pull, Attribute };
    private static readonly string[] KnownInValue = { FieldNames.Id, FieldNames.Name, FieldNames.Colour, Years };
    private static readonly string[] KnownInParty = { FieldNames.Id, FieldNames.Name, ShortName, FieldNames.Colour, From, Until, Replaces, FieldNames.Tags, Notes, LuckOf };
    private static readonly string[] KnownInEvent = { FieldNames.Id, Year, FieldNames.Name, PartyField, Strength, OnlyTrait, OnlyValue };
    private static readonly string[] KnownInDated = { Year, Numbers };

    /// <summary>Writes the "societies" list (left out when there is none).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The countries.</param>
    public static void Write(Utf8JsonWriter writer, SocietyBook book)
    {
        if (book.IsEmpty)
        {
            return;
        }

        writer.WriteStartArray(FieldNames.Societies);
        foreach (Society society in book.Societies)
        {
            WriteSociety(writer, society);
        }

        foreach (string rawText in book.FromNewerApps)
        {
            writer.WriteRawValue(rawText);
        }

        writer.WriteEndArray();
    }

    private static void WriteSociety(Utf8JsonWriter writer, Society society)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, society.Id);
        writer.WriteString(FieldNames.Name, society.Name);
        WriteOptional(writer, State, society.StateId);
        writer.WriteNumber(Start, society.Start);
        writer.WriteNumber(End, society.End);
        writer.WriteNumber(CycleYears, society.CycleYears);
        writer.WriteNumber(People, society.People);
        writer.WriteNumber(GroupSize, society.GroupSize);
        writer.WriteNumber(Growth, society.Growth);
        WriteList(writer, Traits, society.Traits, WriteTrait);
        WriteList(writer, Parties, society.Parties, WriteParty);
        WriteTable(writer, Leanings, society.Leanings);
        writer.WriteNumber(Turnout, society.Turnout);
        writer.WriteNumber(Swings, society.Swings);
        writer.WriteNumber(Surprises, society.Surprises);
        writer.WriteNumber(WearOfPower, society.WearOfPower);
        writer.WriteNumber(LocalDifferences, society.LocalDifferences);
        WriteList(writer, Events, society.Events, WriteEvent);
        writer.WriteNumber(Institutes, society.Institutes);
        writer.WriteNumber(PollSample, society.PollSample);
        writer.WriteNumber(PollSlant, society.PollSlant);
        WriteList(writer, Elections, society.Elections, WriteElection);
        WriteList(writer, Dated, society.Dated, WriteDated);
        writer.WriteNumber(Seed, society.Seed);
        writer.WriteNumber(Rules, society.Rules);
        MapJsonWriter.WriteExtras(writer, society.Extras);
        writer.WriteEndObject();
    }

    private static void WriteTrait(Utf8JsonWriter writer, Trait trait)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, trait.Id);
        writer.WriteString(FieldNames.Name, trait.Name);
        writer.WriteString(Change, ChangeWords[(int)trait.Change]);
        writer.WriteStartArray(FieldNames.Values);
        foreach (TraitValue value in trait.Values)
        {
            writer.WriteStartObject();
            writer.WriteString(FieldNames.Id, value.Id);
            writer.WriteString(FieldNames.Name, value.Name);
            writer.WriteString(FieldNames.Colour, value.Colour.ToHex());
            writer.WriteNumber(Years, value.Years);
            MapJsonWriter.WriteExtras(writer, value.Extras);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
        WriteOptional(writer, StartsVaryWith, trait.StartsVaryWith);
        WriteTable(writer, Starts, trait.Starts);
        WriteOptional(writer, MovesVaryWith, trait.MovesVaryWith);
        WriteTable(writer, Moves, trait.Moves);
        writer.WriteNumber(Pull, trait.Pull);
        WriteOptional(writer, Attribute, trait.AttributeId);
        MapJsonWriter.WriteExtras(writer, trait.Extras);
        writer.WriteEndObject();
    }

    private static void WriteParty(Utf8JsonWriter writer, Party party)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, party.Id);
        writer.WriteString(FieldNames.Name, party.Name);
        WriteOptional(writer, ShortName, party.ShortName.Length > 0 ? party.ShortName : null);
        writer.WriteString(FieldNames.Colour, party.Colour.ToHex());
        WriteOptional(writer, From, party.From);
        WriteOptional(writer, Until, party.Until);
        if (party.Replaces.Count > 0)
        {
            AttributesJson.WriteTextList(writer, Replaces, party.Replaces);
        }

        CharactersJson.WriteTags(writer, party.Tags);
        WriteOptional(writer, Notes, party.Notes.Length > 0 ? party.Notes : null);
        WriteOptional(writer, LuckOf, party.LuckOf);
        MapJsonWriter.WriteExtras(writer, party.Extras);
        writer.WriteEndObject();
    }

    private static void WriteEvent(Utf8JsonWriter writer, OpinionEvent item)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, item.Id);
        writer.WriteNumber(Year, item.Year);
        writer.WriteString(FieldNames.Name, item.Name);
        writer.WriteString(PartyField, item.PartyId);
        writer.WriteNumber(Strength, item.Strength);
        WriteOptional(writer, OnlyTrait, item.OnlyTrait);
        WriteOptional(writer, OnlyValue, item.OnlyValue);
        MapJsonWriter.WriteExtras(writer, item.Extras);
        writer.WriteEndObject();
    }

    private static void WriteDated(Utf8JsonWriter writer, DatedSettings settings)
    {
        writer.WriteStartObject();
        writer.WriteNumber(Year, settings.Year);
        WriteTable(writer, Numbers, settings.Numbers);
        MapJsonWriter.WriteExtras(writer, settings.Extras);
        writer.WriteEndObject();
    }

    private delegate void WriteOne<T>(Utf8JsonWriter writer, T item);

    // A list of things, left out when it is empty.
    private static void WriteList<T>(Utf8JsonWriter writer, string name, IReadOnlyList<T> items, WriteOne<T> writeOne)
    {
        if (items.Count == 0)
        {
            return;
        }

        writer.WriteStartArray(name);
        foreach (T item in items)
        {
            writeOne(writer, item);
        }

        writer.WriteEndArray();
    }

    // A table: { "pa-1|tv-2": 1.5, ... }, left out when it holds nothing.
    private static void WriteTable(Utf8JsonWriter writer, string name, NumberTable table)
    {
        if (table.All.Count == 0)
        {
            return;
        }

        writer.WriteStartObject(name);
        foreach (KeyValuePair<string, double> number in table.All)
        {
            writer.WriteNumber(number.Key, number.Value);
        }

        writer.WriteEndObject();
    }

    private static void WriteOptional(Utf8JsonWriter writer, string name, string? text)
    {
        if (text != null)
        {
            writer.WriteString(name, text);
        }
    }

    private static void WriteOptional(Utf8JsonWriter writer, string name, double? number)
    {
        if (number != null)
        {
            writer.WriteNumber(name, number.Value);
        }
    }
}
