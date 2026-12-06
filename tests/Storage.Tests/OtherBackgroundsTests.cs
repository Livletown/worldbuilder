// OtherBackgroundsTests.cs
//
// WHAT: format 1.8: a map keeps several background images, one shown
// ("background") and the others kept ("otherBackgrounds"). Checks that the
// list is saved and read back, that each image is copied beside the map
// named after its content (so a save never writes over another picture),
// and that a list without a shown image (left by a 1.7 app) still opens.
//
// WHY: the project owner chose "several saved, one shown" (5 December
// 2026); an older app must still see the shown image.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class OtherBackgroundsTests : IDisposable
{
    private static readonly byte[] Shown = { 1, 2, 3 };
    private static readonly byte[] Relief = { 7, 8, 9, 10 };
    private static readonly byte[] Political = { 20, 21 };
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-tests-" + Guid.NewGuid().ToString("N"));

    public OtherBackgroundsTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task Every_image_is_copied_beside_the_map_named_after_its_content_and_comes_back()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(ThreeImages(), path);

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(Shown, reopened.ImageBytes);
        Assert.Equal(2, reopened.Map.OtherBackgrounds.Count);
        Assert.Matches("^Europe\\.background-[0-9a-f]{12}\\.png$", reopened.Map.Background!.FileName);
        Assert.Matches("^Europe\\.background-[0-9a-f]{12}\\.jpg$", reopened.Map.OtherBackgrounds[0].FileName);
        Assert.Equal(new BoundingBox(5, 5, 50, 40), reopened.Map.OtherBackgrounds[0].Area);
        Assert.Equal(Relief, reopened.OtherImageBytes[0]);
        Assert.Equal(Political, reopened.OtherImageBytes[1]);
    }

    [Fact]
    public async Task Switching_the_order_and_saving_again_never_writes_over_another_picture()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(ThreeImages(), path);
        MapWithImage first = await MapFileStore.LoadWithImageAsync(path);

        // "Next image": the relief is shown, the old shown image goes last.
        Map swapped = first.Map.WithBackground(first.Map.OtherBackgrounds[0],
            new List<BackgroundImage> { first.Map.OtherBackgrounds[1], first.Map.Background! });
        await MapFileStore.SaveWithImageAsync(new MapWithImage(swapped, Relief, new List<byte[]?> { Political, Shown }), path);

        // Each picture kept its own file: the first save's map file would
        // still find all of them unchanged.
        Assert.Equal(Shown, File.ReadAllBytes(Path.Combine(folder, first.Map.Background!.FileName)));
        Assert.Equal(Relief, File.ReadAllBytes(Path.Combine(folder, first.Map.OtherBackgrounds[0].FileName)));
        MapWithImage second = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(first.Map.OtherBackgrounds[0].FileName, second.Map.Background!.FileName);
    }

    [Fact]
    public async Task A_missing_other_image_still_opens_and_keeps_its_name()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(ThreeImages(), path);
        MapWithImage opened = await MapFileStore.LoadWithImageAsync(path);
        string reliefName = opened.Map.OtherBackgrounds[0].FileName;
        File.Delete(Path.Combine(folder, reliefName));

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Null(reopened.OtherImageBytes[0]);
        await MapFileStore.SaveWithImageAsync(reopened, path);
        Assert.Contains(reliefName, File.ReadAllText(path));
    }

    [Fact]
    public void A_map_without_other_images_writes_no_list()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("a.png", new BoundingBox(0, 0, 10, 10)));
        Assert.DoesNotContain("otherBackgrounds", MapJsonWriter.Write(map));
    }

    [Fact]
    public void Other_images_without_a_shown_one_show_the_first_one()
    {
        // A 1.7 app that removed the shown image keeps the list it does not know.
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.7\", \"otherBackgrounds\": [ { \"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 },"
            + " { \"file\": \"b.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 } ],");
        Map map = MapJsonReader.Read(text);
        Assert.Equal("a.png", map.Background!.FileName);
        Assert.Equal("b.png", Assert.Single(map.OtherBackgrounds).FileName);
    }

    [Fact]
    public void A_wrong_other_image_is_refused_with_its_place()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.8\", \"background\": { \"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 },"
            + " \"otherBackgrounds\": [ { \"file\": \"../b.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 } ],");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("otherBackgrounds[0].file", error.Message);
    }

    private static MapWithImage ThreeImages()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("photo.png", new BoundingBox(0, 0, 100, 80)),
            new List<BackgroundImage>
            {
                new BackgroundImage("relief.jpg", new BoundingBox(5, 5, 50, 40)),
                new BackgroundImage("political.png", new BoundingBox(0, 0, 30, 30)),
            });
        return new MapWithImage(map, Shown, new List<byte[]?> { Relief, Political });
    }
}
