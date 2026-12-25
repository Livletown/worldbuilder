// SharedPartsFileTests.cs
//
// WHAT: reading a map file for "Import characters and states"
// (SharedPartsFile): only the characters and states come back; every ID is
// new and every place naming it follows (upper states, kinds of link,
// fathers, functions, holdings, flags); a date with the number of one of
// the open map's dates takes its ID, the others get new ones, unused dates
// are left out; fields from a newer app are kept; flag pictures beside the
// file come along; and importing a map into ITSELF keeps both copies.
// Also: an exported file (a map with no provinces) opens again as a map.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class SharedPartsFileTests : IDisposable
{
    private const string Parts = """
        "attributes": [
          { "id": "at-owner", "name": "Owner", "kind": "category", "choices": [ { "id": "cc-1", "name": "Runios", "colour": "#3a7bd5" } ] },
          { "id": "at-st", "name": "States", "kind": "states",
            "linkKinds": [ { "id": "lk-vas", "name": "Vassal", "drawnInUpperColour": false, "oath": "fealty" } ],
            "states": [ { "id": "st-france", "name": "France", "colour": "#1565c0", "motto": "Montjoie" },
                        { "id": "st-burgundy", "name": "Burgundy", "colour": "#c62828", "upper": "st-france", "link": "lk-vas",
                          "linkChanges": [ { "date": "dt-1477" }, { "date": "dt-1500", "upper": "st-france", "link": "lk-vas" } ] } ] }
        ],
        "dates": [ { "id": "dt-1066", "label": "Year 1066", "order": 1066 },
                   { "id": "dt-1477", "label": "Year 1477", "order": 1477 },
                   { "id": "dt-1500", "label": "Year 1500", "order": 1500 } ],
        "characters": [ { "id": "ch-robert", "name": "Robert" }, { "id": "ch-hugh", "name": "Hugh", "father": "ch-robert" } ],
        "functions": [ { "id": "fn-king", "state": "st-france", "name": "King", "head": true } ],
        "holdings": [ { "id": "hd-1", "character": "ch-robert", "function": "fn-king", "start": 1000 } ],
        "flags": [ { "state": "st-france", "file": "flag-aaaaaaaaaaaa.svg" } ],
        """;

    private const string Values = """
        "values": { "at-owner": "cc-1", "at-st": "st-burgundy" },
        """;

    private static readonly byte[] Svg = System.Text.Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"3\" height=\"2\"/>");

    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-shared-tests-" + Guid.NewGuid().ToString("N"));

    public SharedPartsFileTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private string WriteMap()
    {
        string text = MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.20\",\n" + Parts)
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + Values);
        string path = Path.Combine(folder, "europe.map.json");
        File.WriteAllText(path, text);
        File.WriteAllBytes(Path.Combine(folder, "flag-aaaaaaaaaaaa.svg"), Svg);
        return path;
    }

    // The open map's dates: its own 1477, under another ID.
    private static Timeline Target()
    {
        return Timeline.From(new[] { new HistoryDate("dt-mine", "1477 AD", 1477) });
    }

    [Fact]
    public async Task Only_characters_and_states_come_back_with_new_ids_and_every_reference_follows()
    {
        MapWithImage shared = await SharedPartsFile.LoadForImportAsync(WriteMap(), Target());
        Map map = shared.Map;
        Assert.Empty(map.Provinces);
        AttributeDefinition states = Assert.Single(map.Attributes.Attributes);
        Assert.StartsWith("at-", states.Id);
        Assert.NotEqual("at-st", states.Id);

        PoliticalState france = states.States[0];
        PoliticalState burgundy = states.States[1];
        Assert.StartsWith("st-", france.Id);
        Assert.NotEqual("st-france", france.Id);
        Assert.Equal(france.Id, burgundy.UpperId);
        Assert.Equal(states.LinkKinds[0].Id, burgundy.KindId);
        Assert.NotEqual("lk-vas", burgundy.KindId);

        // 1477 takes the open map's date; 1500 gets a new ID; 1066 (unused) is left out.
        Assert.Equal("dt-mine", burgundy.LinkChanges[0].DateId);
        Assert.StartsWith("dt-", burgundy.LinkChanges[1].DateId);
        Assert.NotEqual("dt-1500", burgundy.LinkChanges[1].DateId);
        Assert.Equal(2, map.Time.Timeline.Dates.Count);

        CharacterBook book = map.Characters;
        Assert.Equal(book.Characters[0].Id, book.Characters[1].FatherId);
        Assert.NotEqual("ch-robert", book.Characters[0].Id);
        Assert.Equal(france.Id, book.Functions[0].StateId);
        Assert.Equal(book.Functions[0].Id, book.Holdings[0].FunctionId);
        Assert.Equal(book.Characters[0].Id, book.Holdings[0].CharacterId);
        Assert.Equal(france.Id, book.Flags[0].StateId);
        Assert.Equal(Svg, shared.PictureBytes[Model.Characters.StateFlag.NameFor(Svg, ".svg")]);  // renamed after its content

        // Fields from a newer app are kept.
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"motto\": \"Montjoie\"", saved);
        Assert.Contains("\"oath\": \"fealty\"", saved);
    }

    [Fact]
    public async Task A_map_imported_into_itself_keeps_both_copies()
    {
        string path = WriteMap();
        MapWithImage whole = await MapFileStore.LoadWithImageAsync(path);
        MapEditor editor = new MapEditor(whole.Map);
        MapWithImage shared = await SharedPartsFile.LoadForImportAsync(path, editor.Timed.Timeline);
        Assert.True(editor.Execute(new ImportSharedPartsCommand(shared.Map, "at-st")).WasDone);
        Assert.Equal(4, editor.Timed.Starting.Find("at-st")!.States.Count);
        Assert.Equal(4, editor.Characters.Characters.Count);
        Assert.Equal(3, editor.Timed.Timeline.Dates.Count);   // every date already there, by number
        Assert.Equal(2, editor.Characters.Flags.Count);

        // The map with both copies saves and opens again.
        Map reopened = MapJsonReader.Read(MapJsonWriter.Write(editor.ToDocument()));
        Assert.Equal(4, reopened.Characters.Characters.Count);
    }

    [Fact]
    public async Task An_exported_file_is_a_map_with_no_provinces_that_opens_again()
    {
        MapWithImage whole = await MapFileStore.LoadWithImageAsync(WriteMap());
        Map shared = SharedParts.Of(whole.Map);
        string exported = Path.Combine(folder, "export", "people.map.json");
        Directory.CreateDirectory(Path.GetDirectoryName(exported)!);
        await MapFileStore.SaveWithImageAsync(new MapWithImage(shared, null, null, whole.PictureBytes), exported);
        Assert.True(File.Exists(Path.Combine(folder, "export", "flag-aaaaaaaaaaaa.svg")));

        MapWithImage again = await SharedPartsFile.LoadForImportAsync(exported, Timeline.Empty);
        Assert.Equal(2, again.Map.Characters.Characters.Count);
        Assert.Equal(2, again.Map.Attributes.Attributes[0].States.Count);
        Assert.Single(again.PictureBytes);
    }

    [Fact]
    public async Task Leftovers_of_gone_states_are_not_imported_onto_the_open_maps_states()
    {
        // An older app removed the state "st-gone" but kept its function and flag.
        string text = MinimalFiles.Triangle
            .Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.20\",\n" + Parts.Replace(
                "\"flags\": [ { \"state\": \"st-france\", \"file\": \"flag-aaaaaaaaaaaa.svg\" } ],",
                "\"flags\": [ { \"state\": \"st-france\", \"file\": \"flag-aaaaaaaaaaaa.svg\" }, { \"state\": \"st-gone\", \"file\": \"flag-aaaaaaaaaaaa.svg\" } ],")
                .Replace("\"functions\": [", "\"functions\": [ { \"id\": \"fn-gone\", \"state\": \"st-gone\", \"name\": \"Duke\" },"))
            .Replace("\"name\": \"Triangle\",", "\"name\": \"Triangle\",\n" + Values);
        string path = Path.Combine(folder, "old.map.json");
        File.WriteAllText(path, text);
        Map original = await MapFileStore.LoadAsync(path);
        Assert.Equal(2, original.Characters.Functions.Count);

        MapWithImage shared = await SharedPartsFile.LoadForImportAsync(path, Timeline.Empty);
        Assert.Single(shared.Map.Characters.Functions);
        Assert.Single(shared.Map.Characters.Flags);
    }
}
