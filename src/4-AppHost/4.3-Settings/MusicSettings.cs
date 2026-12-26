// MusicSettings.cs (subset 4.3 Settings)
//
// WHAT: keeps the user's choices about the music (on or off, volume, last
// track, shuffle, repeat) in the file "music-settings.json" of the app's
// folder.
//
// WHY SO FORGIVING: a damaged file, or one that cannot be written, costs
// the user one click on the volume. So the starting choices are used and
// nobody is disturbed, unlike the name lists, which are the user's work.
// For the same reason the file is written directly, without the slower care
// of SafeFileWriter (2.2): it is saved at each new track, maybe while the
// user is drawing.

using System;
using System.IO;
using System.Text.Json;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.AppHost.Settings;

/// <summary>The music choices of this computer, in the app's folder (see the file header).</summary>
public sealed class MusicSettings : IMusicChoicesStore
{
    /// <summary>The settings file's name inside the app's folder.</summary>
    public const string FileName = "music-settings.json";

    private readonly string path;

    /// <summary>Keeps the choices in a folder.</summary>
    /// <param name="appFolder">The app's own folder (AppFolders.AppData() in 4.2); created when first saving.</param>
    public MusicSettings(string appFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(appFolder);
        path = Path.Combine(appFolder, FileName);
    }

    /// <inheritdoc/>
    public MusicChoices Load()
    {
        try
        {
            if (!File.Exists(path))
            {
                return MusicChoices.Starting;
            }

            MusicChoices? read = JsonSerializer.Deserialize<MusicChoices>(File.ReadAllText(path));
            if (read == null)
            {
                return MusicChoices.Starting;
            }

            // A file changed by hand could hold any number, or no track.
            return read with { Volume = Math.Clamp(read.Volume, 0, 1), TrackFileName = read.TrackFileName ?? "" };
        }
        catch (Exception error) when (error is JsonException || error is IOException || error is UnauthorizedAccessException)
        {
            return MusicChoices.Starting;
        }
    }

    /// <inheritdoc/>
    public void Save(MusicChoices choices)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);  // does nothing if the folder exists
            File.WriteAllText(path, JsonSerializer.Serialize(choices));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            // Not saved: see the file header.
        }
    }
}
