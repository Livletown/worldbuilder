// BackgroundAngleTests.cs
//
// WHAT: format 1.23 (0.43.0): the turn of background images is saved in
// the top-level "backgroundAngles" field, under each image's file name.
// Checks that it is written only for turned images, read back, kept when
// the images are copied beside the map (their names then change), and
// that a wrong angle is refused with its place.
//
// WHY: the project owner asked to rotate the background image; the turn
// must survive saving, and a map without a turned image must be written
// exactly as before.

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

public sealed class BackgroundAngleTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-tests-" + Guid.NewGuid().ToString("N"));

    public BackgroundAngleTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public void An_unturned_image_writes_no_angles()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("a.png", new BoundingBox(0, 0, 10, 10)));
        Assert.DoesNotContain("backgroundAngles", MapJsonWriter.Write(map));
    }

    [Fact]
    public void Turned_images_are_written_and_read_back()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("a.png", new BoundingBox(0, 0, 10, 10), 12.5),
            new List<BackgroundImage>
            {
                new BackgroundImage("b.png", new BoundingBox(0, 0, 20, 10)),
                new BackgroundImage("c.png", new BoundingBox(0, 0, 20, 10), 370),
            });
        string text = MapJsonWriter.Write(map);
        Assert.Contains("backgroundAngles", text);
        Assert.DoesNotContain("\"b.png\": ", text);  // not turned: not listed

        Map read = MapJsonReader.Read(text);
        Assert.Equal(12.5, read.Background!.AngleDegrees);
        Assert.Equal(0, read.OtherBackgrounds[0].AngleDegrees);
        Assert.Equal(10, read.OtherBackgrounds[1].AngleDegrees);  // 370 degrees is 10
        Assert.Equal(new BoundingBox(0, 0, 10, 10), read.Background.Area);
    }

    [Fact]
    public async Task The_angles_follow_the_images_when_they_are_copied_beside_the_map()
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage("photo.png", new BoundingBox(0, 0, 100, 80), -45),
            new List<BackgroundImage> { new BackgroundImage("relief.jpg", new BoundingBox(5, 5, 50, 40), 90) });
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(new MapWithImage(map, new byte[] { 1, 2 }, new List<byte[]?> { new byte[] { 3 } }), path);

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.NotEqual("photo.png", reopened.Map.Background!.FileName);  // renamed after the map
        Assert.Equal(-45, reopened.Map.Background.AngleDegrees);
        Assert.Equal(90, reopened.Map.OtherBackgrounds[0].AngleDegrees);
    }

    [Fact]
    public void A_wrong_angle_is_refused_with_its_place()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.23\", \"background\": { \"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10 },"
            + " \"backgroundAngles\": { \"a.png\": \"twelve\" },");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("backgroundAngles.a.png", error.Message);
    }

    [Fact]
    public void Angles_are_brought_between_minus_180_and_180()
    {
        Assert.Equal(-90, BackgroundImage.NormalAngle(270));
        Assert.Equal(180, BackgroundImage.NormalAngle(-180));
        Assert.Equal(0, BackgroundImage.NormalAngle(-720));
        Assert.Equal(10, BackgroundImage.NormalAngle(-350));
    }
}
