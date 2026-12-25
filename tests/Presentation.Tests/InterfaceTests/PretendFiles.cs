// PretendFiles.cs
//
// WHAT: an IMapFiles that keeps "files" in memory, for testing the window's
// rules (when to save, what is unsaved, recovery) without touching the disk.
// The real files are tested in Storage.Tests.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Files in memory (see the file header).</summary>
public sealed class PretendFiles : IMapFiles
{
    /// <summary>The saved "files", by path.</summary>
    public Dictionary<string, MapWithImage> Saved { get; } = new Dictionary<string, MapWithImage>();

    /// <summary>Every autosave, in order.</summary>
    public List<MapWithImage> Autosaves { get; } = new List<MapWithImage>();

    /// <summary>How many times ForgetAutosave was called.</summary>
    public int Forgotten { get; private set; }

    /// <summary>Maps left by a "crash".</summary>
    public List<RecoverableMap> LeftOver { get; } = new List<RecoverableMap>();

    /// <summary>The content of each left-over map, by ID.</summary>
    public Dictionary<string, MapWithImage> LeftOverContent { get; } = new Dictionary<string, MapWithImage>();

    /// <summary>When true, saving and autosaving fail like a full disk.</summary>
    public bool DiskFull { get; set; }

    /// <summary>When set, saving waits for this task (a slow disk).</summary>
    public Task? SlowDisk { get; set; }

    /// <inheritdoc/>
    public Task<MapWithImage> OpenAsync(string path)
    {
        if (!Saved.TryGetValue(path, out MapWithImage? content))
        {
            throw new FileNotFoundException("No such file: " + path);
        }

        return Task.FromResult(content);
    }

    /// <inheritdoc/>
    /// <remarks>In memory: the saved map's shared parts as they are (no new IDs; the real renaming is tested in Storage.Tests).</remarks>
    public Task<MapWithImage> OpenForImportAsync(string path, Timeline target)
    {
        if (!Saved.TryGetValue(path, out MapWithImage? content))
        {
            throw new FileNotFoundException("No such file: " + path);
        }

        return Task.FromResult(new MapWithImage(SharedParts.Of(content.Map), null, null, content.PictureBytes));
    }

    /// <inheritdoc/>
    public async Task SaveAsync(MapWithImage content, string path)
    {
        if (DiskFull)
        {
            throw new IOException("The disk is full.");
        }

        if (SlowDisk != null)
        {
            await SlowDisk;
        }

        Saved[path] = content;
    }

    /// <inheritdoc/>
    public Task AutosaveAsync(MapWithImage content, string? originalPath)
    {
        if (DiskFull)
        {
            throw new IOException("The disk is full.");
        }

        Autosaves.Add(content);
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public void ForgetAutosave()
    {
        Forgotten++;
    }

    /// <inheritdoc/>
    public IReadOnlyList<RecoverableMap> FindRecoverable()
    {
        return new List<RecoverableMap>(LeftOver);
    }

    /// <inheritdoc/>
    public Task<MapWithImage> RecoverAsync(RecoverableMap map)
    {
        return Task.FromResult(LeftOverContent[map.Id]);
    }

    /// <inheritdoc/>
    public void DiscardRecoverable(RecoverableMap map)
    {
        LeftOver.Remove(map);
    }
}
