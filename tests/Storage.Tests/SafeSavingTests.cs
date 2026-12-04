// SafeSavingTests.cs
//
// WHAT: saving and opening real files on disk, and the safety rule: if
// writing fails halfway, the previous file is left exactly as it was and no
// temporary file is left behind.

using System;
using System.IO;
using System.Threading.Tasks;

using FantasyMap.Storage.FilesAndSaving;
using FantasyMap.Storage.FormatAndVersions;
using Xunit;

using Map = FantasyMap.Model.MapDocument.MapDocument;

namespace FantasyMap.Storage.Tests;

public sealed class SafeSavingTests : IDisposable
{
    // Each test gets its own empty folder, deleted afterwards.
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-tests-" + Guid.NewGuid().ToString("N"));

    public SafeSavingTests()
    {
        Directory.CreateDirectory(folder);
    }

    public void Dispose()
    {
        Directory.Delete(folder, recursive: true);
    }

    [Fact]
    public async Task A_saved_map_opens_again_identically()
    {
        string path = Path.Combine(folder, "map.map.json");
        Map original = TestMaps.Triangle();

        await MapFileStore.SaveAsync(original, path);
        Map reopened = await MapFileStore.LoadAsync(path);

        Assert.Equal(MapJsonWriter.Write(original), MapJsonWriter.Write(reopened));
        Assert.False(File.Exists(path + SafeFileWriter.TemporarySuffix));
    }

    [Fact]
    public async Task Saving_replaces_an_existing_file()
    {
        string path = Path.Combine(folder, "map.map.json");
        File.WriteAllText(path, "old content");

        await MapFileStore.SaveAsync(Map.CreateEmpty(), path);

        Assert.StartsWith("{", File.ReadAllText(path));
    }

    [Fact]
    public async Task Files_are_written_without_a_byte_order_mark()
    {
        string path = Path.Combine(folder, "map.map.json");
        await MapFileStore.SaveAsync(Map.CreateEmpty(), path);
        byte[] bytes = File.ReadAllBytes(path);
        Assert.Equal((byte)'{', bytes[0]);
    }

    [Fact]
    public void A_failure_while_writing_leaves_the_old_file_untouched()
    {
        string path = Path.Combine(folder, "map.map.json");
        File.WriteAllText(path, "precious old map");

        Assert.Throws<IOException>(() => SafeFileWriter.Write(path, stream =>
        {
            stream.WriteByte(1);
            throw new IOException("Pretend the disk is full.");
        }));

        Assert.Equal("precious old map", File.ReadAllText(path));
        Assert.False(File.Exists(path + SafeFileWriter.TemporarySuffix));
    }

    [Fact]
    public async Task Opening_a_broken_file_gives_the_list_of_problems()
    {
        string path = Path.Combine(folder, "broken.map.json");
        File.WriteAllText(path, "{ \"format\": \"worldbuilder-map\" }");
        MapFileException error = await Assert.ThrowsAsync<MapFileException>(() => MapFileStore.LoadAsync(path));
        Assert.Contains("file.formatVersion: is missing", error.Problems);
    }

    [Fact]
    public async Task Opening_a_missing_file_gives_a_file_error()
    {
        await Assert.ThrowsAsync<FileNotFoundException>(() => MapFileStore.LoadAsync(Path.Combine(folder, "none.map.json")));
    }
}
