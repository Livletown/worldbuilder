// AutosaveTests.cs
//
// WHAT: autosave and crash recovery (AutosaveStore). A crash is imitated by
// leaving a slot's files without a locked lock file, which is exactly what
// a crashed app leaves behind (the operating system frees its locks).

using System;
using System.IO;
using System.Threading.Tasks;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FilesAndSaving;
using Xunit;

namespace Worldbuilder.Storage.Tests;

public sealed class AutosaveTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public async Task A_running_app_s_copy_is_never_offered_to_another_running_app()
    {
        using AutosaveStore first = new AutosaveStore(folder);
        await first.SaveAsync(new MapWithImage(TestMaps.Triangle(), null), "C:/maps/a.map.json");
        using AutosaveStore second = new AutosaveStore(folder);
        Assert.Empty(second.FindLeftOver());
        Assert.Empty(first.FindLeftOver()); // nor to itself
    }

    [Fact]
    public async Task A_normal_close_leaves_nothing_to_recover()
    {
        AutosaveStore first = new AutosaveStore(folder);
        await first.SaveAsync(new MapWithImage(TestMaps.Triangle(), null), null);
        first.Dispose();
        using AutosaveStore next = new AutosaveStore(folder);
        Assert.Empty(next.FindLeftOver());
        Assert.Single(Directory.GetFiles(folder)); // only the new app's lock
    }

    [Fact]
    public async Task Forget_deletes_the_copy_but_keeps_the_slot_locked()
    {
        using AutosaveStore store = new AutosaveStore(folder);
        await store.SaveAsync(new MapWithImage(TestMaps.Triangle(), null), null);
        store.Forget();
        Assert.Single(Directory.GetFiles(folder));
        Assert.EndsWith(".lock", Directory.GetFiles(folder)[0]);
    }

    [Fact]
    public async Task A_crashed_app_s_copy_is_found_opened_with_its_image_then_deleted()
    {
        string crashedId = await LeaveACrashedCopy("C:/maps/Europe.map.json", withLockFile: true);
        using AutosaveStore store = new AutosaveStore(folder);

        AutosaveEntry entry = Assert.Single(store.FindLeftOver());
        Assert.Equal(crashedId, entry.Id);
        Assert.Equal("C:/maps/Europe.map.json", entry.OriginalPath);

        MapWithImage recovered = await store.LoadAsync(entry);
        Assert.Equal(TestMaps.Triangle().Provinces.Count, recovered.Map.Provinces.Count);
        Assert.Equal(new byte[] { 7, 8, 9 }, recovered.ImageBytes);

        store.Delete(entry);
        Assert.Empty(store.FindLeftOver());
        Assert.Single(Directory.GetFiles(folder)); // only this app's lock
    }

    [Fact]
    public async Task Left_over_copies_come_newest_first_and_a_map_never_saved_has_no_original()
    {
        string older = await LeaveACrashedCopy(null, withLockFile: false);
        File.SetLastWriteTime(Path.Combine(folder, older + ".map.json"), DateTime.Now.AddHours(-2));
        string newer = await LeaveACrashedCopy(null, withLockFile: false);

        using AutosaveStore store = new AutosaveStore(folder);
        var found = store.FindLeftOver();
        Assert.Equal(2, found.Count);
        Assert.Equal(newer, found[0].Id);
        Assert.Equal(older, found[1].Id);
        Assert.Null(found[0].OriginalPath);
    }

    // Writes a slot as a crashed app leaves it: the copy, its image, the
    // original path and (optionally) an unlocked lock file. Returns its ID.
    private async Task<string> LeaveACrashedCopy(string? originalPath, bool withLockFile)
    {
        string id = Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(folder);
        MapDocument map = TestMaps.Triangle().WithBackground(new BackgroundImage("p.png", new BoundingBox(0, 0, 10, 10)));
        await MapFileStore.SaveWithImageAsync(new MapWithImage(map, new byte[] { 7, 8, 9 }), Path.Combine(folder, id + ".map.json"));
        File.WriteAllText(Path.Combine(folder, id + ".original.txt"), originalPath ?? "");
        if (withLockFile)
        {
            File.WriteAllText(Path.Combine(folder, id + ".lock"), "");
        }

        return id;
    }
}
