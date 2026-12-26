// AppPreferenceSettings.cs (subset 4.3 Settings)
//
// WHAT: keeps the choices of the settings window (theme, shortcuts, what
// is open at start, maps opened lately...) in the file "app-settings.json"
// of the app's folder. The window (set 3) asks through the
// IPreferenceStore description; the file's text is made by
// AppPreferencesText (subset 3.3), next to the settings it describes.
//
// A COMPUTER WITHOUT THE FILE starts with the usual settings. A file that
// cannot be read, or that a newer app wrote, is copied aside before
// anything could replace it (SettingsFileGuard.cs).

using System;
using System.IO;
using System.Text;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Storage.FilesAndSaving;

namespace Worldbuilder.AppHost.Settings;

/// <summary>The app's settings on this computer, in the app's folder (see the file header).</summary>
public sealed class AppPreferenceSettings : IPreferenceStore
{
    /// <summary>The settings file's name inside the app's folder.</summary>
    public const string FileName = "app-settings.json";

    private readonly SettingsFileGuard guard;

    /// <summary>Keeps the settings in a folder.</summary>
    /// <param name="appFolder">The app's own folder (AppFolders.AppData() in 4.2); created when first saving.</param>
    public AppPreferenceSettings(string appFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(appFolder);
        guard = new SettingsFileGuard(Path.Combine(appFolder, FileName));
    }

    /// <inheritdoc/>
    public AppPreferences Load(out string? problem)
    {
        return guard.Load(
            path => File.Exists(path) ? AppPreferencesText.Read(File.ReadAllText(path)) : AppPreferences.Default,
            AppPreferencesText.IsNewer, AppPreferences.Default, "settings", out problem);
    }

    /// <inheritdoc/>
    public void Save(AppPreferences preferences)
    {
        byte[] text = Encoding.UTF8.GetBytes(AppPreferencesText.Write(preferences));
        guard.SaveWith(path => SafeFileWriter.Write(path, stream => stream.Write(text, 0, text.Length)));
    }
}
