// MapPackageTests.cs
//
// WHAT: the map as one file (".worldmap", 0.65.0): everything comes back,
// pictures included, with nothing written beside it; the file is an ordinary
// zip; a damaged or foreign file is refused with a clear message; and a file
// stored when this kind of file was new still opens.
// WHY: a map sent to a friend must arrive whole, and old kinds of files must
// still open.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class MapPackageTests : IDisposable
{
    private static readonly byte[] Shown = { 1, 2, 3 };
    private static readonly byte[] Other = { 7, 8, 9, 10 };
    private static readonly byte[] Face = { 20, 21 };
    private static readonly byte[] Cross = { 30, 31, 32 };
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-package-tests-" + Guid.NewGuid().ToString("N"));

    public MapPackageTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task One_file_holds_the_map_and_every_picture()
    {
        string path = Path.Combine(folder, "Europe.WorldMap");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), path);
        Assert.Equal(new[] { path }, Directory.GetFiles(folder));  // nothing beside it

        // Its name does not matter when opening.
        string renamed = Path.Combine(folder, "sent by mail.zip");
        File.Move(path, renamed);
        CheckEverything(await MapFileStore.LoadWithImageAsync(renamed));
        Assert.NotEmpty((await MapFileStore.LoadAsync(renamed)).Provinces);

        using ZipArchive zip = ZipFile.OpenRead(renamed);
        Assert.Equal(5, zip.Entries.Count);
        using StreamReader reader = new StreamReader(zip.GetEntry("map.json")!.Open());
        Assert.Contains("\"format\": \"worldbuilder-map\"", reader.ReadToEnd());
    }

    [Fact]
    public async Task A_map_goes_from_separate_files_to_one_file_and_back()
    {
        string old = Path.Combine(folder, "Old.map.json");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), old);
        string one = Path.Combine(folder, "New.worldmap");
        await MapFileStore.SaveWithImageAsync(await MapFileStore.LoadWithImageAsync(old), one);
        CheckEverything(await MapFileStore.LoadWithImageAsync(one));

        string back = Path.Combine(folder, "Back.map.json");
        await MapFileStore.SaveWithImageAsync(await MapFileStore.LoadWithImageAsync(one), back);
        CheckEverything(await MapFileStore.LoadWithImageAsync(back));
    }

    [Fact]
    public async Task A_picture_that_was_not_found_does_not_stop_saving_or_opening()
    {
        MapWithImage whole = MapWithEverything();
        string path = Path.Combine(folder, "Europe.worldmap");
        await MapFileStore.SaveWithImageAsync(new MapWithImage(whole.Map, null, new byte[]?[] { Other }, null), path);
        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Assert.True(opened.IsImageMissing);
        Assert.Equal(whole.Map.Background!.FileName, opened.Map.Background!.FileName);
        Assert.Equal(Other, opened.OtherImageBytes[0]);
        Assert.Empty(opened.PictureBytes);
    }

    [Fact]
    public async Task A_damaged_or_foreign_file_is_refused_in_plain_words()
    {
        string path = Path.Combine(folder, "Europe.worldmap");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), path);
        byte[] bytes = File.ReadAllBytes(path);
        File.WriteAllBytes(path, bytes.AsSpan(0, bytes.Length / 2).ToArray());
        MapFileException damaged = await Assert.ThrowsAsync<MapFileException>(() => MapFileStore.LoadWithImageAsync(path));
        Assert.Contains("damaged", string.Join(" ", damaged.Problems));

        string foreign = Path.Combine(folder, "holiday.zip");
        using (ZipArchive zip = ZipFile.Open(foreign, ZipArchiveMode.Create))
        {
            using StreamWriter writer = new StreamWriter(zip.CreateEntry("beach.txt").Open(), Encoding.UTF8);
            writer.Write("sun");
        }

        MapFileException noMap = await Assert.ThrowsAsync<MapFileException>(() => MapFileStore.LoadWithImageAsync(foreign));
        Assert.Contains("holds no map", string.Join(" ", noMap.Problems));
    }

    // .NET does not check a zip's checksums: without our own check, one map in six opened changed.
    [Fact]
    public async Task One_changed_byte_never_opens_as_a_different_map()
    {
        string path = Path.Combine(folder, "Europe.worldmap");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), path);
        byte[] good = File.ReadAllBytes(path);
        string expected = MapJsonWriter.Write((await MapFileStore.LoadWithImageAsync(path)).Map);
        int refused = 0;
        for (int i = 40; i < 600; i += 7)
        {
            byte[] changed = (byte[])good.Clone();
            changed[i] ^= 4;
            File.WriteAllBytes(path, changed);
            try
            {
                Assert.Equal(expected, MapJsonWriter.Write((await MapFileStore.LoadWithImageAsync(path)).Map));
            }
            catch (MapFileException)
            {
                refused++;
            }
        }

        Assert.True(refused > 50, refused + " refused");
    }

    [Fact]
    public async Task A_damaged_picture_is_left_out_and_the_map_still_opens()
    {
        string path = Path.Combine(folder, "Europe.worldmap");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), path);
        byte[] bytes = File.ReadAllBytes(path);

        // The portrait is stored as it is: its two bytes follow its name.
        int name = Encoding.Latin1.GetString(bytes).IndexOf("portrait-", bytes.AsSpan().IndexOf("PK"u8) + 1000, StringComparison.Ordinal);
        int face = bytes.AsSpan(name).IndexOf(Face) + name;
        bytes[face] ^= 1;
        File.WriteAllBytes(path, bytes);
        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal("Robert", opened.Map.Characters.Find("ch-1")!.Name);
        Assert.Equal(StateFlag.NameFor(Cross, ".svg"), Assert.Single(opened.PictureBytes).Key);
    }

    [Fact]
    public async Task Saving_keeps_parts_of_a_newer_version_and_pictures_the_window_refused()
    {
        string path = Path.Combine(folder, "Europe.worldmap");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), path);
        using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Update))
        {
            using Stream seal = zip.CreateEntry("seal-1.png").Open();
            seal.Write(Other);
        }

        // As the window does: the map again, with only the pictures it could show (here none).
        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        Map sameMap = opened.Map;
        await MapFileStore.SaveWithImageAsync(new MapWithImage(sameMap, null, null, null) { KeptParts = opened.KeptParts }, path);
        CheckEverything(await MapFileStore.LoadWithImageAsync(path));
        using (ZipArchive zip = ZipFile.OpenRead(path))
        {
            Assert.NotNull(zip.GetEntry("seal-1.png"));
        }

        // A picture the user removed is not kept.
        MapWithImage none = new MapWithImage(TestMaps.Triangle(), null) { KeptParts = opened.KeptParts };
        await MapFileStore.SaveWithImageAsync(none, path);
        using ZipArchive last = ZipFile.OpenRead(path);
        Assert.Equal(new[] { "map.json", "seal-1.png" }, last.Entries.Select(part => part.FullName));
    }

    [Fact]
    public async Task An_own_symbol_is_kept_in_one_file_and_beside_a_text_map()
    {
        string name = OwnPicture.NameFor(Face, ".png");
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[] { SymbolKind.OfPicture(name, "Oracle", 1.5).At(new Position(1, 1), 5, 0) }));
        MapWithImage content = new MapWithImage(editor.ToDocument(), null, null, new Dictionary<string, byte[]> { [name] = Face, ["symbol-unused.png"] = Cross });
        foreach (string file in new[] { "a.worldmap", "b.map.json" })
        {
            string path = Path.Combine(folder, file);
            await MapFileStore.SaveWithImageAsync(content, path);
            MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
            Assert.Equal(Face, Assert.Single(opened.PictureBytes).Value);

            // The symbol erased: its picture leaves the one file.
            MapWithImage erased = new MapWithImage(TestMaps.Triangle(), null) { KeptParts = opened.KeptParts };
            await MapFileStore.SaveWithImageAsync(erased, path);
            Assert.Empty((await MapFileStore.LoadWithImageAsync(path)).PictureBytes);
        }

        using ZipArchive zip = ZipFile.OpenRead(Path.Combine(folder, "a.worldmap"));
        Assert.Single(zip.Entries);
    }

    [Fact]
    public async Task A_renamed_one_file_map_stays_one_file_when_saved()
    {
        string path = Path.Combine(folder, "Europe.zip");
        await MapFileStore.SaveWithImageAsync(MapWithEverything(), Path.Combine(folder, "Europe.worldmap"));
        File.Move(Path.Combine(folder, "Europe.worldmap"), path);
        await MapFileStore.SaveWithImageAsync(await MapFileStore.LoadWithImageAsync(path), path);
        Assert.Equal(new[] { path }, Directory.GetFiles(folder));
        CheckEverything(await MapFileStore.LoadWithImageAsync(path));
    }

    // Never change or delete the stored file: every later app must open it.
    [Fact]
    public async Task The_first_one_file_map_still_opens()
    {
        string stored = Path.Combine(AppContext.BaseDirectory, "TestFiles", "old-versions", "one-file-0.65.0.worldmap");
        CheckEverything(await MapFileStore.LoadWithImageAsync(stored));
    }

    private static MapWithImage MapWithEverything()
    {
        string portrait = CharacterPortrait.NameFor(Face, ".jpg");
        string flag = StateFlag.NameFor(Cross, ".svg");
        MapEditor editor = new MapEditor(TestMaps.Triangle());
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert") { PortraitFileName = portrait })).WasDone);
        Assert.True(editor.Execute(new SetStateFlagCommand("st-1", null, flag)).WasDone);
        Map map = editor.ToDocument().WithBackground(new BackgroundImage("trace.png", new BoundingBox(0, 0, 100, 80), 15),
            new[] { new BackgroundImage("relief.jpg", new BoundingBox(5, 5, 50, 40)) });
        return new MapWithImage(map, Shown, new byte[]?[] { Other }, new Dictionary<string, byte[]> { [portrait] = Face, [flag] = Cross });
    }

    private static void CheckEverything(MapWithImage opened)
    {
        Assert.Single(opened.Map.Provinces);
        Assert.Equal("Robert", opened.Map.Characters.Find("ch-1")!.Name);
        Assert.Equal(Shown, opened.ImageBytes);
        Assert.Equal(15, opened.Map.Background!.AngleDegrees);
        Assert.Equal(Other, Assert.Single(opened.OtherImageBytes));
        Assert.Equal(new BoundingBox(5, 5, 50, 40), opened.Map.OtherBackgrounds[0].Area);
        Assert.Equal(2, opened.PictureBytes.Count);
        Assert.Equal(Face, opened.PictureBytes[CharacterPortrait.NameFor(Face, ".jpg")]);
        Assert.Equal(Cross, opened.PictureBytes[StateFlag.NameFor(Cross, ".svg")]);
    }
}
