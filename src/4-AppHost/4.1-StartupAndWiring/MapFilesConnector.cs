// MapFilesConnector.cs (subset 4.1 Startup and wiring)
//
// WHAT: the bridge between the window (set 3), which asks for files through
// the IMapFiles description, and the storage set (2), which does the work.
//
// WHY HERE: set 3 may not use set 2 (architecture rule), so the one place
// that knows both, the app host, connects them. This file only passes calls
// on; every decision about files is in storage.
//
// If the recovery folder cannot be used (an unusual, locked-down computer),
// the app still works: autosave is simply off.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Storage.FilesAndSaving;
using Worldbuilder.Storage.OldFileUpgrades;

namespace Worldbuilder.AppHost.StartupAndWiring;

/// <summary>Connects IMapFiles (set 3) to MapFileStore and AutosaveStore (set 2).</summary>
public sealed class MapFilesConnector : IMapFiles, IDisposable
{
    private readonly AutosaveStore? autosave;

    /// <summary>Creates the connector; autosave uses the given folder.</summary>
    /// <param name="recoveryFolder">The private recovery folder (see AppFolders.Recovery).</param>
    public MapFilesConnector(string recoveryFolder)
    {
        try
        {
            autosave = new AutosaveStore(recoveryFolder);
        }
        catch (IOException)
        {
            autosave = null;
        }
        catch (UnauthorizedAccessException)
        {
            autosave = null;
        }
    }

    /// <inheritdoc/>
    public Task<MapWithImage> OpenAsync(string path)
    {
        // Files of older major versions are upgraded by subset 2.3. To build
        // the app without it, pass null here
        // (src/2-Storage/2.3-OldFileUpgrades/README.md).
        return MapFileStore.LoadWithImageAsync(path, KnownMigrations.Chain());
    }

    /// <inheritdoc/>
    public Task<MapWithImage> OpenForImportAsync(string path, Timeline target)
    {
        return SharedPartsFile.LoadForImportAsync(path, target, KnownMigrations.Chain());
    }

    /// <inheritdoc/>
    public Task SaveAsync(MapWithImage content, string path)
    {
        return MapFileStore.SaveWithImageAsync(content, path);
    }

    /// <inheritdoc/>
    public Task AutosaveAsync(MapWithImage content, string? originalPath)
    {
        return autosave == null ? Task.CompletedTask : autosave.SaveAsync(content, originalPath);
    }

    /// <inheritdoc/>
    public void ForgetAutosave()
    {
        autosave?.Forget();
    }

    /// <inheritdoc/>
    public IReadOnlyList<RecoverableMap> FindRecoverable()
    {
        List<RecoverableMap> found = new List<RecoverableMap>();
        if (autosave != null)
        {
            foreach (AutosaveEntry entry in autosave.FindLeftOver())
            {
                found.Add(new RecoverableMap(entry.Id, entry.OriginalPath, entry.SavedAt));
            }
        }

        return found;
    }

    /// <inheritdoc/>
    public Task<MapWithImage> RecoverAsync(RecoverableMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (autosave == null)
        {
            throw new InvalidOperationException("Autosave is off on this computer.");
        }

        return autosave.LoadAsync(ToEntry(map));
    }

    /// <inheritdoc/>
    public void DiscardRecoverable(RecoverableMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        autosave?.Delete(ToEntry(map));
    }

    /// <summary>Releases this app's recovery slot (call when the app closes normally).</summary>
    public void Dispose()
    {
        autosave?.Dispose();
    }

    private static AutosaveEntry ToEntry(RecoverableMap map)
    {
        return new AutosaveEntry(map.Id, map.OriginalPath, map.SavedAt);
    }
}
