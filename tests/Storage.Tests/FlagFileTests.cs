// FlagFileTests.cs
//
// WHAT: flags of states in map files (format 1.20): the "flags" list is
// read and saved back the same; nothing is written for a map without
// flags; a newer app's field and a flag of a missing state are kept; a
// file name with a folder, of another kind, or two flags of one state with
// one start are refused with a clear message. And the pictures themselves
// (PictureFiles): written beside the map file under their own names, read
// back when opening, and a missing picture does not stop the map opening.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class FlagFileTests : IDisposable
{
    private const string Flags = """
        "flags": [
          { "state": "st-runios", "file": "flag-aaaaaaaaaaaa.svg" },
          { "state": "st-runios", "from": 1205.5, "file": "flag-bbbbbbbbbbbb.png", "motto": "Ever onward" },
          { "state": "st-gone", "from": -20, "file": "flag-cccccccccccc.jpeg" }
        ],
        """;

    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-flag-tests-" + Guid.NewGuid().ToString("N"));

    public FlagFileTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private static string Triangle(string body)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.20\",\n" + body);
    }

    [Fact]
    public void Flags_are_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle(Flags));
        CharacterBook book = map.Characters;
        Assert.Equal(3, book.Flags.Count);
        Assert.Equal("flag-aaaaaaaaaaaa.svg", book.FlagAt("st-runios", 1205)!.FileName);
        Assert.Equal("flag-bbbbbbbbbbbb.png", book.FlagAt("st-runios", 1205.5)!.FileName);
        Assert.Equal(-20, book.FlagAt("st-gone", 0)!.From);

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"formatVersion\": \"1.30\"", saved);
        Assert.Contains("\"motto\": \"Ever onward\"", saved);  // a newer app's field is kept
        Assert.Contains("\"st-gone\"", saved);                 // a flag of a missing state is kept
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Fact]
    public void A_map_without_flags_writes_no_list()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));
        Assert.DoesNotContain("\"flags\"", saved);
    }

    [Theory]
    [InlineData("""
        "flags": [ { "state": "st-a", "file": "../secret.png" } ],
        """, "flags[0].file: '../secret.png' is not a plain")]
    [InlineData("""
        "flags": [ { "state": "st-a", "file": "C:\\maps\\flag.png" } ],
        """, "is not a plain")]
    [InlineData("""
        "flags": [ { "state": "st-a", "file": "notes.txt" } ],
        """, "is not a plain")]
    [InlineData("""
        "flags": [ { "state": "st-a", "file": "CON.png" } ],
        """, "is not a plain")]
    [InlineData("""
        "flags": [ { "file": "flag.png" } ],
        """, "flags[0].state: is missing")]
    [InlineData("""
        "flags": [ { "state": "st-a" } ],
        """, "flags[0].file")]
    [InlineData("""
        "flags": [ { "state": "st-a", "from": "1200", "file": "flag.png" } ],
        """, "flags[0].from")]
    [InlineData("""
        "flags": [ { "state": "st-a", "from": 5, "file": "a.png" }, { "state": "st-a", "from": 5, "file": "b.png" } ],
        """, "flags: The state 'st-a' has two flags from 5")]
    [InlineData("""
        "flags": [ "st-a" ],
        """, "flags[0]: must be an object")]
    public void Broken_flags_are_refused_with_a_clear_message(string body, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(body)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }

    // A map with one flag from the start and one from 1300 (two pictures).
    private static (MapWithImage Content, string First, string Second) MapWithTwoFlags()
    {
        byte[] first = { 1, 2, 3 };
        byte[] second = { 4, 5, 6, 7 };
        string firstName = StateFlag.NameFor(first, ".svg");
        string secondName = StateFlag.NameFor(second, ".PNG");
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        Assert.True(editor.Execute(new SetStateFlagCommand("st-runios", null, firstName)).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-runios", 1300, secondName)).WasDone);
        Dictionary<string, byte[]> pictures = new Dictionary<string, byte[]>
        {
            [firstName] = first,
            [secondName] = second,
            ["flag-000000000000.png"] = new byte[] { 9 },  // a picture the map does not name: never written
        };
        return (new MapWithImage(editor.ToDocument(), null, null, pictures), firstName, secondName);
    }

    [Fact]
    public async Task Flag_pictures_are_written_beside_the_map_and_read_back()
    {
        (MapWithImage content, string first, string second) = MapWithTwoFlags();
        Assert.Equal(2, content.PictureBytes.Count);  // only the flags the map names
        Assert.EndsWith(".png", second);           // the ending is written in lowercase
        string path = Path.Combine(folder, "Runios.map.json.gz");
        await MapFileStore.SaveWithImageAsync(content, path);

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(folder, first)));
        Assert.Equal(new byte[] { 4, 5, 6, 7 }, File.ReadAllBytes(Path.Combine(folder, second)));
        Assert.False(File.Exists(Path.Combine(folder, "flag-000000000000.png")));

        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(2, opened.Map.Characters.Flags.Count);
        Assert.Equal(new byte[] { 4, 5, 6, 7 }, opened.PictureBytes[second]);
    }

    [Fact]
    public async Task A_missing_flag_picture_does_not_stop_the_map_from_opening()
    {
        (MapWithImage content, string first, string second) = MapWithTwoFlags();
        string path = Path.Combine(folder, "Runios.map.json");
        await MapFileStore.SaveWithImageAsync(content, path);
        File.Delete(Path.Combine(folder, first));

        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(2, opened.Map.Characters.Flags.Count);  // both flags are still in the map
        Assert.False(opened.PictureBytes.ContainsKey(first));
        Assert.True(opened.PictureBytes.ContainsKey(second));
    }

    [Fact]
    public void A_flag_name_comes_from_the_picture_content()
    {
        byte[] picture = { 10, 20, 30 };
        Assert.Equal(StateFlag.NameFor(picture, ".svg"), StateFlag.NameFor(new byte[] { 10, 20, 30 }, ".SVG"));
        Assert.NotEqual(StateFlag.NameFor(picture, ".svg"), StateFlag.NameFor(new byte[] { 10, 20, 31 }, ".svg"));
        Assert.Matches("^flag-[0-9a-f]{12}\\.svg$", StateFlag.NameFor(picture, ".svg"));
        Assert.Throws<ArgumentException>(() => StateFlag.NameFor(picture, ".gif"));
    }

    [Fact]
    public async Task Save_as_in_another_folder_copies_the_pictures_and_saving_again_writes_nothing_new()
    {
        (MapWithImage content, string first, string _) = MapWithTwoFlags();
        string elsewhere = Path.Combine(folder, "elsewhere");
        Directory.CreateDirectory(elsewhere);
        await MapFileStore.SaveWithImageAsync(content, Path.Combine(folder, "a.map.json"));
        await MapFileStore.SaveWithImageAsync(content, Path.Combine(elsewhere, "a.map.json"));
        Assert.True(File.Exists(Path.Combine(elsewhere, first)));

        System.DateTime written = File.GetLastWriteTimeUtc(Path.Combine(folder, first));
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await MapFileStore.SaveWithImageAsync(content, Path.Combine(folder, "a.map.json"));
        Assert.Equal(written, File.GetLastWriteTimeUtc(Path.Combine(folder, first)));  // same bytes: not written again
    }

    [Fact]
    public async Task A_different_file_with_a_flags_name_is_never_replaced()
    {
        // A map edited by hand names "holiday.jpg"; the folder already has another holiday.jpg.
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        Assert.True(editor.Execute(new SetStateFlagCommand("st-a", null, "holiday.jpg")).WasDone);
        MapWithImage content = new MapWithImage(editor.ToDocument(), null, null,
            new Dictionary<string, byte[]> { ["holiday.jpg"] = new byte[] { 1, 2 } });
        File.WriteAllBytes(Path.Combine(folder, "holiday.jpg"), new byte[] { 9, 9, 9 });
        string path = Path.Combine(folder, "a.map.json");
        IOException error = await Assert.ThrowsAsync<IOException>(() => MapFileStore.SaveWithImageAsync(content, path));
        Assert.Contains("holiday.jpg", error.Message);
        Assert.Equal(new byte[] { 9, 9, 9 }, File.ReadAllBytes(Path.Combine(folder, "holiday.jpg")));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task The_autosave_folder_deletes_flag_pictures_no_copy_uses_any_more()
    {
        (MapWithImage content, string first, string second) = MapWithTwoFlags();
        string recovery = Path.Combine(folder, "recovery");
        using (AutosaveStore store = new AutosaveStore(recovery))
        {
            await store.SaveAsync(content, null);
            Assert.True(File.Exists(Path.Combine(recovery, first)));
        }

        // Fresh pictures are kept for an hour (another running app may have just written them); old ones go.
        Assert.True(File.Exists(Path.Combine(recovery, first)));
        File.SetLastWriteTimeUtc(Path.Combine(recovery, first), System.DateTime.UtcNow.AddHours(-2));
        File.WriteAllBytes(Path.Combine(recovery, "flag-hand-made.png"), new byte[] { 1 });
        File.SetLastWriteTimeUtc(Path.Combine(recovery, "flag-hand-made.png"), System.DateTime.UtcNow.AddHours(-2));
        PictureFiles.DeleteUnused(recovery, System.TimeSpan.FromHours(1));
        Assert.False(File.Exists(Path.Combine(recovery, first)));
        Assert.True(File.Exists(Path.Combine(recovery, second)));                 // still young
        Assert.True(File.Exists(Path.Combine(recovery, "flag-hand-made.png")));   // not a name the app makes
    }

    [Fact]
    public void Starts_of_0_and_minus_0_are_the_same_start()
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle("""
            "flags": [ { "state": "st-a", "from": 0, "file": "a.png" }, { "state": "st-a", "from": -0.0, "file": "b.png" } ],
            """)));
        Assert.Contains("two flags from 0", string.Join(" | ", error.Problems));
    }
}
