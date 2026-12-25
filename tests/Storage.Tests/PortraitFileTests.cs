// PortraitFileTests.cs
//
// WHAT: portraits of characters in map files (format 1.29): the "portrait"
// field is read and saved back the same, and not written without one; a
// name with a folder or of another kind is refused with a clear message.
// And the pictures (PictureFiles): written beside the map file, read back,
// taken along by an import, a missing one does not stop the map opening,
// and the autosave folder drops those no map uses any more.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class PortraitFileTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-portrait-tests-" + Guid.NewGuid().ToString("N"));

    public PortraitFileTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    private static string Triangle(string portrait)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.29\",\n\"characters\": [ { \"id\": \"ch-1\", \"name\": \"Robert\", \"portrait\": " + portrait + " }, { \"id\": \"ch-2\" } ],");
    }

    [Fact]
    public void A_portrait_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("\"portrait-aaaaaaaaaaaa.png\""));
        Assert.Equal("portrait-aaaaaaaaaaaa.png", map.Characters.Find("ch-1")!.PortraitFileName);
        Assert.Null(map.Characters.Find("ch-2")!.PortraitFileName);
        string saved = MapJsonWriter.Write(map);
        Assert.Equal(2, saved.Split("\"portrait\":").Length);  // written once: not for the person without one
        Assert.Equal(saved, MapJsonWriter.Write(MapJsonReader.Read(saved)));
    }

    [Theory]
    [InlineData("\"../secret.png\"", "characters[0].portrait: '../secret.png' is not a plain")]
    [InlineData("\"C:\\\\maps\\\\face.png\"", "is not a plain")]
    [InlineData("\"face.svg\"", "is not a plain")]
    [InlineData("\"\"", "characters[0].portrait")]
    [InlineData("5", "characters[0].portrait")]
    public void A_wrong_portrait_is_refused_with_a_clear_message(string portrait, string expected)
    {
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(Triangle(portrait)));
        Assert.Contains(expected, string.Join(" | ", error.Problems));
    }

    // Robert with a portrait, a state with a flag, and a picture nobody uses.
    private static (MapWithImage Content, string Portrait, string Flag) MapWithPictures()
    {
        byte[] face = { 1, 2, 3 };
        byte[] cross = { 4, 5 };
        string portrait = CharacterPortrait.NameFor(face, ".JPG");
        string flag = StateFlag.NameFor(cross, ".svg");
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert") { PortraitFileName = portrait })).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-1", null, flag)).WasDone);
        Dictionary<string, byte[]> pictures = new Dictionary<string, byte[]>
        {
            [portrait] = face,
            [flag] = cross,
            ["portrait-000000000000.png"] = new byte[] { 9 },
        };
        return (new MapWithImage(editor.ToDocument(), null, null, pictures), portrait, flag);
    }

    [Fact]
    public async Task Portraits_and_flags_are_written_beside_the_map_and_read_back()
    {
        (MapWithImage content, string portrait, string flag) = MapWithPictures();
        string path = Path.Combine(folder, "a.map.json");
        await MapFileStore.SaveWithImageAsync(content, path);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(folder, portrait)));
        Assert.False(File.Exists(Path.Combine(folder, "portrait-000000000000.png")));

        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(new byte[] { 1, 2, 3 }, opened.PictureBytes[portrait]);
        Assert.Equal(new byte[] { 4, 5 }, opened.PictureBytes[flag]);

        // Imported into another map: a new ID, the same portrait.
        MapWithImage shared = await SharedPartsFile.LoadForImportAsync(path, Timeline.Empty);
        Character robert = Assert.Single(shared.Map.Characters.Characters);
        Assert.NotEqual("ch-1", robert.Id);
        Assert.Equal(portrait, robert.PortraitFileName);
        Assert.True(shared.PictureBytes.ContainsKey(portrait));

        // Its file gone: the map still opens, and still names it.
        File.Delete(Path.Combine(folder, portrait));
        MapWithImage without = await MapFileStore.LoadWithImageAsync(path);
        Assert.False(without.PictureBytes.ContainsKey(portrait));
        Assert.Equal(portrait, without.Map.Characters.Find("ch-1")!.PortraitFileName);
    }

    [Fact]
    public async Task A_picture_edited_outside_the_app_stays_and_does_not_block_saving()
    {
        (MapWithImage content, string portrait, string _) = MapWithPictures();
        string path = Path.Combine(folder, "a.map.json");
        await MapFileStore.SaveWithImageAsync(content, path);
        File.WriteAllBytes(Path.Combine(folder, portrait), new byte[] { 7, 7 });
        await MapFileStore.SaveWithImageAsync(content, path);
        Assert.Equal(new byte[] { 7, 7 }, File.ReadAllBytes(Path.Combine(folder, portrait)));

        // The app's own autosave folder holds what the app shows: replaced there.
        string recovery = Path.Combine(folder, "recovery");
        Directory.CreateDirectory(recovery);
        File.WriteAllBytes(Path.Combine(recovery, portrait), new byte[] { 7, 7 });
        using AutosaveStore store = new AutosaveStore(recovery);
        await store.SaveAsync(content, null);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(recovery, portrait)));
    }

    [Fact]
    public async Task An_import_names_pictures_after_their_content()
    {
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert") { PortraitFileName = "king.png" })).WasDone);
        byte[] face = { 1, 2, 3 };
        string path = Path.Combine(folder, "a.map.json");
        await MapFileStore.SaveWithImageAsync(
            new MapWithImage(editor.ToDocument(), null, null, new Dictionary<string, byte[]> { ["king.png"] = face }), path);
        MapWithImage shared = await SharedPartsFile.LoadForImportAsync(path, Timeline.Empty);
        string name = CharacterPortrait.NameFor(face, ".png");
        Assert.Equal(name, Assert.Single(shared.Map.Characters.Characters).PortraitFileName);
        Assert.Equal(face, shared.PictureBytes[name]);
    }

    [Fact]
    public async Task The_autosave_folder_deletes_old_portraits_no_copy_uses()
    {
        (MapWithImage content, string portrait, string _) = MapWithPictures();
        await MapFileStore.SaveWithImageAsync(content, Path.Combine(folder, "a.map.json"));
        string unused = Path.Combine(folder, "portrait-000000000000.png");
        string handMade = Path.Combine(folder, "portrait-of-me.png");
        foreach (string path in new[] { unused, handMade })
        {
            File.WriteAllBytes(path, new byte[] { 9 });
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddHours(-2));
        }

        File.SetLastWriteTimeUtc(Path.Combine(folder, portrait), DateTime.UtcNow.AddHours(-2));
        PictureFiles.DeleteUnused(folder, TimeSpan.FromHours(1));
        Assert.False(File.Exists(unused));
        Assert.True(File.Exists(handMade));                         // not a name the app makes
        Assert.True(File.Exists(Path.Combine(folder, portrait)));  // the map uses it
    }
}
