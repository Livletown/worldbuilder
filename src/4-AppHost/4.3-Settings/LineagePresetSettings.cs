// LineagePresetSettings.cs (subset 4.3 Settings)
//
// WHAT: keeps the lineage generator's presets of this computer (spec 5.2,
// "presets saved and reused"; 5.3, in the app's settings) in the file
// "lineage-presets.json" of the app's folder, and writes or reads the
// files made by Export and Import. The window (set 3) asks through the
// ILineagePresetStore description; the file layout is in subset 2.2
// (LineagePresetsFile.cs).
//
// A COMPUTER WITHOUT THE FILE starts with the presets "Medieval" and
// "Elves" (LineagePresets.Starting). A file that cannot be read, or that
// a newer app wrote, is copied aside before anything could replace it
// (SettingsFileGuard.cs), as for the name lists.

using System;
using System.IO;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Storage.FilesAndSaving;

namespace Worldbuilder.AppHost.Settings;

/// <summary>The lineage presets of this computer, in the app's folder (see the file header).</summary>
public sealed class LineagePresetSettings : ILineagePresetStore
{
    /// <summary>The settings file's name inside the app's folder.</summary>
    public const string FileName = "lineage-presets.json";

    private readonly SettingsFileGuard guard;

    /// <summary>Keeps the presets in a folder.</summary>
    /// <param name="appFolder">The app's own folder (AppFolders.AppData() in 4.2); created when first saving.</param>
    public LineagePresetSettings(string appFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(appFolder);
        guard = new SettingsFileGuard(Path.Combine(appFolder, FileName));
    }

    /// <inheritdoc/>
    public LineagePresets Load(out string? problem)
    {
        return guard.Load(path => LineagePresetsFile.Load(path) ?? LineagePresets.Starting, LineagePresetsFile.IsNewerThanThisApp,
            LineagePresets.Starting, "lineage presets", out problem);
    }

    /// <inheritdoc/>
    public void Save(LineagePresets presets)
    {
        guard.SaveWith(path => LineagePresetsFile.Save(path, presets));
    }

    /// <inheritdoc/>
    public void Export(string exportPath, LineagePresets presets)
    {
        LineagePresetsFile.Save(exportPath, presets);
    }

    /// <inheritdoc/>
    public LineagePresets Import(string importPath)
    {
        if (!File.Exists(importPath))
        {
            throw new FileNotFoundException("The file '" + importPath + "' does not exist.");
        }

        return LineagePresetsFile.Load(importPath) ?? LineagePresets.Empty;
    }
}
