// OtherBackgroundsTests.cs
//
// WHAT: format 1.8: a map keeps several background images, one shown
// ("background") and the others kept ("otherBackgrounds"). Checks that the
// list is saved and read back, that each image is copied beside the map
// with a number, and that a list without a shown image is refused.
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
    public async Task Every_image_is_copied_beside_the_map_with_a_number_and_comes_back()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(ThreeImages(), path);

        Assert.Equal(Shown, File.ReadAllBytes(Path.Combine(folder, "Europe.background.png")));
        Assert.Equal(Relief, File.ReadAllBytes(Path.Combine(folder, "Europe.background-2.jpg")));
        Assert.Equal(Political, File.ReadAllBytes(Path.Combine(folder, "Europe.background-3.png")));

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(Shown, reopened.ImageBytes);
        Assert.Equal(2, reopened.Map.OtherBackgrounds.Count);
        Assert.Equal("Europe.background-2.jpg", reopened.Map.OtherBackgrounds[0].FileName);
        Assert.Equal(new BoundingBox(5, 5, 50, 40), reopened.Map.OtherBackgrounds[0].Area);
        Assert.Equal(Relief, reopened.OtherImageBytes[0]);
        Assert.Equal(Political, reopened.OtherImageBytes[1]);
    }

    [Fact]
    public async Task A_missing_other_image_still_opens_and_keeps_its_name()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(ThreeImages(), path);
        File.Delete(Path.Combine(folder, "Europe.background-2.jpg"));

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Null(reopened.OtherImageBytes[0]);
        await MapFileStore.SaveWithImageAsync(reopened, path);
        Assert.Contains("Europe.background-2.jpg", File.ReadAllText(path));
    }

    [Fact]
    public void A_map_without_other_images_writes_no_list()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("a.png", new BoundingBox(0, 0, 10, 10)));
        Assert.DoesNotContain("otherBackgrounds", MapJsonWriter.Write(map));
    }

    [Fact]
    public void Other_images_without_a_shown_one_are_refused()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.8\", \"otherBackgrounds\": [ { \"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 } ],");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("beside a \"background\"", error.Message);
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
