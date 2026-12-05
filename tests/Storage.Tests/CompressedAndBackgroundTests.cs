// CompressedAndBackgroundTests.cs
//
// WHAT: step 6 storage: compressed map files (.gz), the background image
// saved as a copy BESIDE the map file (the project owner's choice), and the
// "background" field of format 1.1.

using System;
using System.IO;
using System.Threading.Tasks;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class CompressedAndBackgroundTests : IDisposable
{
    private static readonly byte[] PictureBytes = { 1, 2, 3, 4, 5, 250 };
    private static readonly BoundingBox PictureArea = new BoundingBox(-10, 20, 1590.5, 1020);
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-tests-" + Guid.NewGuid().ToString("N"));

    public CompressedAndBackgroundTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_compressed_file_is_smaller_starts_with_the_gzip_mark_and_opens_identically()
    {
        Map original = TestMaps.Triangle();
        string plain = Path.Combine(folder, "a.map.json");
        string packed = Path.Combine(folder, "a.map.json.gz");
        await MapFileStore.SaveAsync(original, plain);
        await MapFileStore.SaveAsync(original, packed);

        byte[] bytes = File.ReadAllBytes(packed);
        Assert.Equal(0x1F, bytes[0]);
        Assert.Equal(0x8B, bytes[1]);
        Assert.True(bytes.Length < new FileInfo(plain).Length);
        Map reopened = await MapFileStore.LoadAsync(packed);
        Assert.Equal(MapJsonWriter.Write(original), MapJsonWriter.Write(reopened));
    }

    [Fact]
    public async Task A_compressed_file_opens_whatever_its_name()
    {
        string packed = Path.Combine(folder, "a.map.json.gz");
        await MapFileStore.SaveAsync(TestMaps.Triangle(), packed);
        string renamed = Path.Combine(folder, "renamed.json");
        File.Move(packed, renamed);
        Map reopened = await MapFileStore.LoadAsync(renamed);
        Assert.Equal(TestMaps.Triangle().Provinces.Count, reopened.Provinces.Count);
    }

    [Fact]
    public async Task A_damaged_compressed_file_is_refused_with_a_clear_message()
    {
        string path = Path.Combine(folder, "broken.map.json.gz");
        File.WriteAllBytes(path, new byte[] { 0x1F, 0x8B, 8, 0, 9, 9, 9 });
        MapFileException error = await Assert.ThrowsAsync<MapFileException>(() => MapFileStore.LoadAsync(path));
        Assert.Contains("damaged", error.Problems[0]);
    }

    [Theory]
    [InlineData("Europe.map.json", ".png", "Europe.background.png")]
    [InlineData("Europe.map.json.gz", ".jpg", "Europe.background.jpg")]
    [InlineData("Europe.MAP.JSON", ".png", "Europe.background.png")]
    [InlineData("notes.json", ".png", "notes.background.png")]
    [InlineData("odd", ".png", "odd.background.png")]
    [InlineData("x.map.json", "", "x.background")]
    public void The_image_beside_is_named_after_the_map(string mapName, string extension, string expected)
    {
        Assert.Equal(expected, BackgroundFiles.NameBeside(Path.Combine(folder, mapName), extension));
    }

    [Fact]
    public async Task The_image_is_copied_beside_the_map_and_comes_back_when_opening()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(WithPicture("old photo.png"), path);

        Assert.Equal(PictureBytes, File.ReadAllBytes(Path.Combine(folder, "Europe.background.png")));
        string text = File.ReadAllText(path);
        Assert.Contains("\"file\": \"Europe.background.png\"", text);
        Assert.Contains("\"formatVersion\": \"" + FormatVersion.Current + "\"", text);

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.Equal(PictureBytes, reopened.ImageBytes);
        Assert.Equal(PictureArea, reopened.Map.Background!.Area);
        Assert.False(reopened.IsImageMissing);
    }

    [Fact]
    public async Task Save_as_in_another_folder_takes_the_image_along()
    {
        string first = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(WithPicture("p.png"), first);
        MapWithImage opened = await MapFileStore.LoadWithImageAsync(first);

        string other = Path.Combine(folder, "copy");
        Directory.CreateDirectory(other);
        string second = Path.Combine(other, "Asia.map.json.gz");
        await MapFileStore.SaveWithImageAsync(opened, second);
        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(second);
        Assert.Equal(PictureBytes, reopened.ImageBytes);
        Assert.Equal("Asia.background.png", reopened.Map.Background!.FileName);
    }

    [Fact]
    public async Task A_missing_image_does_not_stop_the_map_from_opening_and_is_not_forgotten()
    {
        string path = Path.Combine(folder, "Europe.map.json");
        await MapFileStore.SaveWithImageAsync(WithPicture("p.png"), path);
        File.Delete(Path.Combine(folder, "Europe.background.png"));

        MapWithImage reopened = await MapFileStore.LoadWithImageAsync(path);
        Assert.True(reopened.IsImageMissing);

        // Saving again keeps naming the image (it may come back later).
        await MapFileStore.SaveWithImageAsync(reopened, path);
        Assert.Contains("Europe.background.png", File.ReadAllText(path));
    }

    [Fact]
    public void A_version_1_0_file_without_background_still_opens()
    {
        Map map = MapJsonReader.Read(MinimalFiles.Triangle);
        Assert.Null(map.Background);
        Assert.DoesNotContain("\"background\"", MapJsonWriter.Write(map));
    }

    [Theory]
    [InlineData("\"file\": \"../secret.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10", "plain image file name")]
    [InlineData("\"file\": \"C:\\\\x.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10", "plain image file name")]
    [InlineData("\"file\": \"passwords.txt\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10", "plain image file name")]
    [InlineData("\"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 0, \"height\": 10", "above 0")]
    [InlineData("\"file\": \"a.png\", \"x\": 1e308, \"y\": 0, \"width\": 1e308, \"height\": 10", "too large")]
    [InlineData("\"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10", "height")]
    [InlineData("\"file\": \"a.png\", \"x\": 0, \"y\": 0, \"width\": 10, \"height\": 10, \"opacity\": 1", "unknown field")]
    public void A_wrong_background_field_is_refused_with_its_place(string fields, string expectedWords)
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",",
            "\"formatVersion\": \"1.1\", \"background\": { " + fields + " },");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains(expectedWords, error.Message);
    }

    private static MapWithImage WithPicture(string fileName)
    {
        Map map = TestMaps.Triangle().WithBackground(new BackgroundImage(fileName, PictureArea));
        return new MapWithImage(map, PictureBytes);
    }
}
