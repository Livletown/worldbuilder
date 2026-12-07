// NameListSettings.cs (subset 4.3 Settings)
//
// WHAT: keeps the name lists of this computer (spec 5.3) in the app's own
// folder, in the file "name-lists.json", and writes or reads the files
// made by Export and Import. The window (set 3) asks through the
// INameListStore description; the file layout is in subset 2.2
// (NameListsFile.cs).
//
// WHY HERE: the lists are a per-computer setting, not part of a map, and
// this subset is the home of the app's settings. Only the app host may
// use both the window (set 3) and storage (set 2).
//
// A FILE THAT CANNOT BE READ, OR WRITTEN BY A NEWER APP, is copied aside
// before anything could replace it (SettingsFileGuard.cs), so the user's
// lists are never silently lost.

using System;
using System.IO;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Storage.FilesAndSaving;

namespace Worldbuilder.AppHost.Settings;

/// <summary>The name lists of this computer, in the app's folder (see the file header).</summary>
public sealed class NameListSettings : INameListStore
{
    /// <summary>The settings file's name inside the app's folder.</summary>
    public const string FileName = "name-lists.json";

    private readonly SettingsFileGuard guard;

    /// <summary>Keeps the lists in a folder.</summary>
    /// <param name="appFolder">The app's own folder (AppFolders.AppData() in 4.2); created when first saving.</param>
    public NameListSettings(string appFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(appFolder);
        guard = new SettingsFileGuard(Path.Combine(appFolder, FileName));
    }

    /// <inheritdoc/>
    public NameLibrary Load(out string? problem)
    {
        return guard.Load(NameListsFile.Load, NameListsFile.IsNewerThanThisApp, NameLibrary.Empty, "name lists", out problem);
    }

    /// <inheritdoc/>
    public void Save(NameLibrary library)
    {
        guard.SaveWith(path => NameListsFile.Save(path, library));
    }

    /// <inheritdoc/>
    public void Export(string exportPath, NameLibrary lists)
    {
        NameListsFile.Save(exportPath, lists);
    }

    /// <inheritdoc/>
    public NameLibrary Import(string importPath)
    {
        if (!File.Exists(importPath))
        {
            throw new FileNotFoundException("The file '" + importPath + "' does not exist.");
        }

        return NameListsFile.Load(importPath);
    }
}
