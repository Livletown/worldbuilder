// LineagePresetFileTests.cs
//
// WHAT: the file of lineage generator presets (LineagePresetsFile, the
// app's settings and the Export files): saved and read back the same; a
// missing file gives null (the app then starts with LineagePresets.Starting);
// this computer's presets saved before "Modern" existed get it once;
// a missing or wrong number takes the Medieval value; a preset without a
// name is skipped; a file of another kind, of a newer major version or
// not JSON is refused with the reason; a newer minor version is noticed.

using System;
using System.IO;
using Worldbuilder.Model.Generators;
using Worldbuilder.Storage.FilesAndSaving;
using Xunit;

namespace Worldbuilder.Storage.Tests;

public sealed class LineagePresetFileTests
{
    [Fact]
    public void Presets_are_saved_and_read_back_the_same()
    {
        LineagePresets presets = LineagePresets.Starting.WithSaved("Dwarves", LineageSettings.Medieval with { LifespanMax = 250, Generations = 7 });
        string folder = Path.Combine(Path.GetTempPath(), "wb-presets-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "lineage-presets.json");
        try
        {
            Assert.Null(LineagePresetsFile.Load(path));
            LineagePresetsFile.Save(path, presets);
            LineagePresets read = LineagePresetsFile.Load(path)!;
            Assert.Equal(presets.Names(), read.Names());
            for (int i = 0; i < presets.Presets.Count; i++)
            {
                Assert.Equal(presets.Presets[i].Settings, read.Presets[i].Settings);
            }

            Assert.Contains("\"format\": \"worldbuilder-lineage-presets\"", File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Fact]
    public void Reading_is_lenient()
    {
        string text = """
            { "format": "worldbuilder-lineage-presets", "formatVersion": "1.4", "future": true,
              "presets": [
                { "name": "Short", "generations": 2, "childrenMin": 5, "childrenMax": 1, "lifespanMax": "long", "colour": "red" },
                { "generations": 3 },
                { "name": "  ", "generations": 3 },
                { "name": "Short", "generations": 9 } ] }
            """;
        LineagePresets read = LineagePresetsFile.FromText(text);
        Assert.Equal(new[] { "Short", "Short (2)" }, read.Names());
        LineageSettings first = read.Presets[0].Settings;
        Assert.Equal(2, first.Generations);
        Assert.Equal(5, first.ChildrenMax);  // checked: never below the minimum
        Assert.Equal(LineageSettings.Medieval.LifespanMax, first.LifespanMax);  // not a number: the Medieval value
        Assert.True(LineagePresetsFile.IsNewerThanThisApp(text));
        Assert.False(LineagePresetsFile.IsNewerThanThisApp(LineagePresetsFile.ToText(read)));
    }

    [Fact]
    public void Modern_is_added_once_to_presets_saved_before_it_existed()
    {
        string folder = Path.Combine(Path.GetTempPath(), "wb-presets-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, "lineage-presets.json");
        try
        {
            Assert.Equal(new[] { "Medieval", "Elves", "Modern" }, LineagePresetsFile.LoadSettings(path).Names());  // no file yet
            Directory.CreateDirectory(folder);
            string old = "{ \"format\": \"worldbuilder-lineage-presets\", \"formatVersion\": \"1.0\", \"presets\": [ { \"name\": \"Dwarves\" } ] }";
            File.WriteAllText(path, old);
            LineagePresets upgraded = LineagePresetsFile.LoadSettings(path);
            Assert.Equal(new[] { "Dwarves", "Modern" }, upgraded.Names());
            Assert.Equal(LineageSettings.Modern, upgraded.Find("Modern")!.Settings);
            Assert.Equal(new[] { "Dwarves" }, LineagePresetsFile.Load(path)!.Names());  // an import takes the file as it is

            LineagePresetsFile.Save(path, upgraded.Without("Modern"));
            Assert.Equal(new[] { "Dwarves" }, LineagePresetsFile.LoadSettings(path).Names());  // removed: it stays away

            File.WriteAllText(path, old.Replace("Dwarves", "modern"));
            Assert.Equal(new[] { "modern" }, LineagePresetsFile.LoadSettings(path).Names());  // the user's own one is kept
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }
    }

    [Theory]
    [InlineData("{ \"format\": \"worldbuilder-names\", \"formatVersion\": \"1.0\" }", "not a file of lineage presets")]
    [InlineData("{ \"format\": \"worldbuilder-lineage-presets\", \"formatVersion\": \"2.0\" }", "newer version")]
    [InlineData("{ \"format\": \"worldbuilder-lineage-presets\" }", "formatVersion")]
    [InlineData("[1, 2]", "must start with")]
    [InlineData("not json", "not valid JSON")]
    public void Wrong_files_are_refused_with_the_reason(string text, string reason)
    {
        InvalidDataException error = Assert.Throws<InvalidDataException>(() => LineagePresetsFile.FromText(text));
        Assert.Contains(reason, error.Message);
    }
}
