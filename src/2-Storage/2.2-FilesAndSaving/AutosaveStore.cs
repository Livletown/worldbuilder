// AutosaveStore.cs
//
// WHAT: autosave and crash recovery. While the app runs, the map is copied
// every few minutes into a private recovery folder (never over the user's
// own file). When the app closes normally, the copy is deleted. A copy found
// at the next start therefore means the app did not close normally, and the
// map can be recovered.
//
// WHY NOT AUTOSAVE OVER THE USER'S FILE: the user decides when their file
// changes (an experiment they would undo must not be saved for them); and a
// map never saved has no file yet. This is what most editors do (Word,
// Inkscape, LibreOffice) [established].
//
// FILES, for an editing session with ID "3f9a..." (one per running app):
//   3f9a....lock            kept open, locked, while the app runs
//   3f9a....map.json        the autosaved map
//   3f9a....background.png  its background image, if any
//   3f9a....original.txt    the path of the user's own file, if any
//   flag-0b1c2d3e4f5a.svg   its flags' pictures and portraits, named after
//                           their content and so shared by every slot;
//                           those no slot uses any more are deleted once
//                           they are an hour old (PictureFiles.DeleteUnused:
//                           never one another running app has just written)
// The lock tells two running copies of the app apart: a copy whose lock can
// be taken belongs to an app that is no longer running, so it is left over.
// (On macOS, .NET imitates Windows's file locks with "advisory" locks that
// only other .NET programs respect [established]; enough here, since only
// Worldbuilder looks in this folder.)

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Autosaves the map being edited and finds maps left by a crash (see the file header).</summary>
public sealed class AutosaveStore : IDisposable
{
    private const string LockEnding = ".lock";
    private const string MapEnding = ".map.json";
    private const string OriginalEnding = ".original.txt";

    private readonly string folder;
    private readonly string sessionId;
    private FileStream? sessionLock;

    /// <summary>Creates the recovery folder if needed and locks this session's slot in it.</summary>
    /// <param name="recoveryFolder">A private folder, for example ".../Worldbuilder/Recovery".</param>
    /// <exception cref="IOException">The folder cannot be created or written.</exception>
    public AutosaveStore(string recoveryFolder)
    {
        ArgumentNullException.ThrowIfNull(recoveryFolder);
        folder = Path.GetFullPath(recoveryFolder);
        Directory.CreateDirectory(folder);
        sessionId = Guid.NewGuid().ToString("N");
        sessionLock = new FileStream(PathOf(sessionId, LockEnding), FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    /// <summary>Copies the map (and its image) into this session's slot, in the background.</summary>
    /// <param name="content">The map (a read-only snapshot) and its image's bytes.</param>
    /// <param name="originalPath">The user's own file for this map, or null when it was never saved.</param>
    /// <returns>A task that ends when the copy is safely written.</returns>
    public Task SaveAsync(MapWithImage content, string? originalPath)
    {
        ArgumentNullException.ThrowIfNull(content);
        string mapPath = PathOf(sessionId, MapEnding);
        return Task.Run(async () =>
        {
            // The original path first: a crash between the two writes then
            // leaves the new path with the older copy, never a newer copy
            // with an old path (which could be saved over the wrong file).
            string original = originalPath ?? "";
            byte[] bytes = Encoding.UTF8.GetBytes(original);
            SafeFileWriter.Write(PathOf(sessionId, OriginalEnding), stream => stream.Write(bytes, 0, bytes.Length));

            // The image goes beside the copy, named after it, like any save.
            await MapFileStore.SaveWithImageAsync(content, mapPath, privateFolder: true);
        });
    }

    /// <summary>Deletes this session's copy (after a normal save or close: nothing is left to recover).</summary>
    public void Forget()
    {
        DeleteFiles(sessionId, keepLock: true);
    }

    /// <summary>Lists the copies left by apps that are no longer running, newest first.</summary>
    /// <returns>The left-over copies (empty in the usual case).</returns>
    public IReadOnlyList<AutosaveEntry> FindLeftOver()
    {
        List<AutosaveEntry> found = new List<AutosaveEntry>();
        foreach (string mapPath in Directory.GetFiles(folder, "*" + MapEnding))
        {
            string name = Path.GetFileName(mapPath);
            string id = name.Substring(0, name.Length - MapEnding.Length);
            if (id == sessionId || IsStillRunning(id))
            {
                continue;
            }

            string? original = ReadOriginal(id);
            found.Add(new AutosaveEntry(id, original, File.GetLastWriteTime(mapPath)));
        }

        found.Sort((first, second) => second.SavedAt.CompareTo(first.SavedAt));
        return found;
    }

    /// <summary>Opens a left-over copy.</summary>
    /// <param name="entry">A copy from FindLeftOver.</param>
    /// <returns>The map and its image.</returns>
    /// <exception cref="Worldbuilder.Storage.FormatAndVersions.MapFileException">The copy is damaged.</exception>
    public Task<MapWithImage> LoadAsync(AutosaveEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return MapFileStore.LoadWithImageAsync(PathOf(entry.Id, MapEnding));
    }

    /// <summary>Deletes a left-over copy (recovered, or refused by the user).</summary>
    /// <param name="entry">A copy from FindLeftOver.</param>
    public void Delete(AutosaveEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        DeleteFiles(entry.Id, keepLock: false);
    }

    /// <summary>Unlocks and deletes this session's slot (call when the app closes normally).</summary>
    public void Dispose()
    {
        if (sessionLock != null)
        {
            sessionLock.Dispose();
            sessionLock = null;
            DeleteFiles(sessionId, keepLock: false);
        }
    }

    private string PathOf(string id, string ending)
    {
        return Path.Combine(folder, id + ending);
    }

    // A slot belongs to a running app when its lock file is locked. An app
    // that crashed left the file, but the operating system freed its lock.
    private bool IsStillRunning(string id)
    {
        string lockPath = PathOf(id, LockEnding);
        if (!File.Exists(lockPath))
        {
            return false;
        }

        try
        {
            using FileStream probe = new FileStream(lockPath, FileMode.Open, FileAccess.Write, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true; // cannot tell: leave it alone
        }
    }

    private string? ReadOriginal(string id)
    {
        try
        {
            string text = File.ReadAllText(PathOf(id, OriginalEnding), Encoding.UTF8);
            return text.Length == 0 ? null : text;
        }
        catch (IOException)
        {
            return null;
        }
    }

    // Deletes every file of a slot: the map copy, its image (whatever its
    // extension), the original path, and the lock unless keepLock.
    private void DeleteFiles(string id, bool keepLock)
    {
        foreach (string path in Directory.GetFiles(folder, id + ".*"))
        {
            if (keepLock && path.EndsWith(LockEnding, StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
                // A file still in use is left; it does no harm.
            }
            catch (UnauthorizedAccessException)
            {
                // Same as above.
            }
        }

        PictureFiles.DeleteUnused(folder, TimeSpan.FromHours(1));
    }
}
