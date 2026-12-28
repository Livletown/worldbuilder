// SocietiesJsonRead.cs
//
// WHAT: another part of the SocietiesJson class ("partial class"): reads the
// "societies" list (format 1.37): countries, traits, parties, events and
// tables. The rules are in SocietiesJson.cs; the laws in SocietiesJsonLaws.cs.
//
// WHY MOST FIELDS MAY BE MISSING: a missing one takes its usual value, so a
// friend can write a country by hand with only what matters.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reading the countries of the election simulator (see the file header).</summary>
internal static partial class SocietiesJson
{
    /// <summary>Reads the "societies" list (empty when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (the file is then refused).</param>
    /// <returns>The countries read.</returns>
    public static SocietyBook Read(JsonFieldReader top, List<string> problems)
    {
        List<Society> societies = new List<Society>();
        List<string> fromNewerApps = new List<string>();
        foreach (Source source in new Source(top, "", problems, new ReadingNotes()).Objects(FieldNames.Societies))
        {
            // Each country has its own notes and its own problems: those of a
            // country made by a newer app do not matter, it is kept as it is.
            List<string> ownProblems = new List<string>();
            ReadingNotes notes = new ReadingNotes();
            Society society = ReadSociety(source.With(ownProblems, notes));
            if (notes.UsesNewerThings)
            {
                string? rawText = source.Item.WholeRawText();
                if (rawText != null)
                {
                    fromNewerApps.Add(rawText);
                }

                continue;
            }

            problems.AddRange(ownProblems);
            societies.Add(society);
        }

        try
        {
            return new SocietyBook(societies, fromNewerApps);
        }
        catch (ArgumentException twoAlike)
        {
            problems.Add(FieldNames.Societies + ": " + twoAlike.Message);
            return SocietyBook.Empty;
        }
    }

    private static Society ReadSociety(Source source)
    {
        JsonFieldReader item = source.Item;
        Society usual = new Society("", "");
        int rules = source.WholeNumber(Rules, 1);  // always written by the app: without it, the oldest rules
        source.Notes.UsesNewerThings |= rules > Society.RulesNow;
        return new Society(source.Id(), item.Text(FieldNames.Name))
        {
            StateId = source.OptionalId(State),
            Start = source.Number(Start, usual.Start),
            End = source.Number(End, usual.End),
            CycleYears = source.Number(CycleYears, usual.CycleYears),
            People = source.Number(People, usual.People),
            GroupSize = source.Number(GroupSize, usual.GroupSize),
            Growth = source.Number(Growth, usual.Growth),
            Traits = source.Many(Traits, ReadTrait),
            Parties = source.Many(Parties, ReadParty),
            Leanings = source.Table(Leanings),
            Turnout = source.Number(Turnout, usual.Turnout),
            Swings = source.Number(Swings, usual.Swings),
            Surprises = source.Number(Surprises, usual.Surprises),
            WearOfPower = source.Number(WearOfPower, usual.WearOfPower),
            LocalDifferences = source.Number(LocalDifferences, usual.LocalDifferences),
            Events = source.Many(Events, ReadEvent),
            Institutes = source.WholeNumber(Institutes, usual.Institutes),
            PollSample = source.WholeNumber(PollSample, usual.PollSample),
            PollSlant = source.Number(PollSlant, usual.PollSlant),
            Elections = source.Many(Elections, ReadElection),
            Dated = ReadDated(source),
            Seed = source.WholeNumber(Seed, usual.Seed),
            Rules = rules,
            Extras = item.Extras(KnownInSociety),
        };
    }

    private static Trait ReadTrait(Source source)
    {
        return new Trait(source.Id(), source.Item.Text(FieldNames.Name))
        {
            Change = (TraitChange)source.Word(Change, ChangeWords, 0),
            Values = source.Many(FieldNames.Values, ReadValue),
            StartsVaryWith = source.OptionalId(StartsVaryWith),
            Starts = source.Table(Starts),
            MovesVaryWith = source.OptionalId(MovesVaryWith),
            Moves = source.Table(Moves),
            Pull = source.Number(Pull, 0),
            AttributeId = source.OptionalId(Attribute),
            Extras = source.Item.Extras(KnownInTrait),
        };
    }

    private static TraitValue ReadValue(Source source)
    {
        return new TraitValue(source.Id(), source.Item.Text(FieldNames.Name))
        {
            Colour = source.Colour(), Years = source.Number(Years, TraitValue.UsualYears), Extras = source.Item.Extras(KnownInValue),
        };
    }

    private static Party ReadParty(Source source)
    {
        return new Party(source.Id(), source.Item.Text(FieldNames.Name))
        {
            ShortName = source.Item.Has(ShortName) ? source.Item.Text(ShortName) : "",
            Colour = source.Colour(), From = source.OptionalNumber(From), Until = source.OptionalNumber(Until),
            Replaces = source.Texts(Replaces), Tags = source.Texts(FieldNames.Tags), Notes = source.Item.Has(Notes) ? source.Item.Text(Notes) : "", LuckOf = source.OptionalId(LuckOf),
            Extras = source.Item.Extras(KnownInParty),
        };
    }

    private static OpinionEvent ReadEvent(Source source)
    {
        JsonFieldReader item = source.Item;
        return new OpinionEvent(source.Id(), item.Number(Year), item.Text(FieldNames.Name), item.Text(PartyField))
        {
            Strength = source.Number(Strength, -2), OnlyTrait = source.OptionalId(OnlyTrait), OnlyValue = source.OptionalId(OnlyValue),
            Extras = item.Extras(KnownInEvent),
        };
    }

    // The settings of later years, in the order of the years. Two entries for one year would contradict each other.
    private static List<DatedSettings> ReadDated(Source source)
    {
        List<DatedSettings> dated = DatedEditing.InOrder(source.Many(Dated, one => new DatedSettings(one.Item.Number(Year))
        {
            Numbers = one.Table(Numbers, NumberTable.EmptyWithZeros), Extras = one.Item.Extras(KnownInDated),
        }));
        for (int i = 1; i < dated.Count; i++)
        {
            if (dated[i].Year == dated[i - 1].Year)
            {
                source.Problems.Add(JsonFieldReader.Join(source.Path, Dated) + ": the year " + AttributeColours.FormatNumber(dated[i].Year) + " is there twice");
            }
        }

        return dated;
    }

    // What is noticed while one country is read.
    private sealed class ReadingNotes
    {
        // True when it holds something only a newer app understands.
        public bool UsesNewerThings { get; set; }
    }

    // One object of a country, with short ways to read its fields.
    private sealed record Source(JsonFieldReader Item, string Path, List<string> Problems, ReadingNotes Notes)
    {
        // The same object, whose problems and notes go elsewhere.
        public Source With(List<string> problems, ReadingNotes notes)
        {
            return new Source(Item.WithProblems(problems), Path, problems, notes);
        }

        // An object inside this one.
        public Source Inside(JsonObject inner, string name)
        {
            string path = JsonFieldReader.Join(Path, name);
            return new Source(new JsonFieldReader(inner, path, Problems), path, Problems, Notes);
        }

        public string Id()
        {
            return CharactersJson.RequiredId(Item, Problems);
        }

        public string? OptionalId(string name)
        {
            return CharactersJson.ReadOptionalId(Item, name, Problems);
        }

        public double Number(string name, double usual)
        {
            return Item.Has(name) ? Item.Number(name) : usual;
        }

        public double? OptionalNumber(string name)
        {
            return Item.Has(name) ? Item.Number(name) : null;
        }

        public int WholeNumber(string name, int usual)
        {
            return Item.Has(name) ? Item.WholeNumber(name) : usual;
        }

        public bool TrueOrFalse(string name)
        {
            return Item.Has(name) && Item.TrueOrFalse(name);
        }

        public MapColour Colour()
        {
            return Item.Has(FieldNames.Colour) ? AttributesJson.ReadColour(Item, FieldNames.Colour, Problems) : ElectionColours.At(0);
        }

        // An optional list of texts; empty when absent.
        public List<string> Texts(string name)
        {
            return Item.Has(name) ? AttributesJson.ReadTextList(Item, name, Problems) : new List<string>();
        }

        // The place of a word in its list. An unknown word was written by a newer app.
        public int Word(string name, string[] words, int usual)
        {
            if (!Item.Has(name))
            {
                return usual;
            }

            int place = Array.IndexOf(words, Item.Text(name));
            Notes.UsesNewerThings |= place < 0;
            return Math.Max(0, place);
        }

        // A table { "pa-1|tv-2": 1.5 }; empty when absent.
        public NumberTable Table(string name)
        {
            return Table(name, NumberTable.Empty);
        }

        // The same, added to a table that may keep its zeros.
        public NumberTable Table(string name, NumberTable table)
        {
            JsonObject? source = Item.OptionalObject(name);
            if (source != null)
            {
                foreach (KeyValuePair<string, JsonNode?> field in source)
                {
                    string place = JsonFieldReader.Join(JsonFieldReader.Join(Path, name), field.Key);
                    table = table.With(field.Key, JsonFieldReader.NumberFrom(field.Value, place, Problems));
                }
            }

            return table;
        }

        // Every object of an optional list, read one by one.
        public List<T> Many<T>(string name, Func<Source, T> readOne)
        {
            return Objects(name).ConvertAll(inside => readOne(inside));
        }

        // The objects of an optional list, with their place in the file.
        public List<Source> Objects(string name)
        {
            List<Source> objects = new List<Source>();
            if (!Item.Has(name))
            {
                return objects;
            }

            JsonArray list = Item.List(name);
            for (int i = 0; i < list.Count; i++)
            {
                string place = name + "[" + i + "]";
                if (list[i] == null || list[i]!.GetValueKind() != JsonValueKind.Object)
                {
                    Problems.Add(JsonFieldReader.Join(Path, place) + ": must be an object in curly brackets { }");
                    continue;
                }

                objects.Add(Inside(list[i]!.AsObject(), place));
            }

            return objects;
        }
    }
}
