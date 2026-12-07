// SettingsFileGuard.cs (subset 4.3 Settings)
//
// WHAT: the care taken with every settings file of the app (the name lists,
// the lineage presets), written once so each settings file only says HOW
// it is read and written:
//   - A FILE THAT CANNOT BE READ (damaged, or written by a much newer app)
//     is first copied beside itself as "<name>.unreadable-<date>.json", so
//     the user's settings can be recovered; the app then starts without
//     them and says why. When the copy cannot be made, the file is NEVER
//     replaced while the app runs (SaveWith refuses, with the reason).
//   - A FILE OF A NEWER MINOR VERSION (a newer app on this computer) is
//     read, but this app does not know its newer fields and would write
//     them away: it is copied aside the same way ("<name>.newer-<date>.json")
//     before this app first saves over it.

using System;
using System.Globalization;
using System.IO;

namespace Worldbuilder.AppHost.Settings;

/// <summary>Reads and saves one settings file with care (see the file header).</summary>
public sealed class SettingsFileGuard
{
    private readonly string path;
    private bool mustNotReplace;  // true: the file could not be read nor copied aside
    private bool copyBeforeSaving;  // true: a newer app's file, copied aside before the first save

    /// <summary>Guards one file.</summary>
    /// <param name="path">The settings file's full path.</param>
    public SettingsFileGuard(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        this.path = path;
    }

    /// <summary>The settings file's full path.</summary>
    public string Path
    {
        get { return path; }
    }

    /// <summary>Reads the file with the given reader; on failure keeps a copy and gives the fallback.</summary>
    /// <typeparam name="T">What the file holds.</typeparam>
    /// <param name="read">Reads the file (may throw InvalidDataException, IOException or UnauthorizedAccessException).</param>
    /// <param name="isNewer">Tells, from the file's text, whether a newer app wrote it.</param>
    /// <param name="fallback">What to use when the file cannot be read.</param>
    /// <param name="what">The settings in words for the message, for example "name lists".</param>
    /// <param name="problem">Set to the reason in words when the file could not be read; null otherwise.</param>
    /// <returns>What was read, or the fallback.</returns>
    public T Load<T>(Func<string, T> read, Func<string, bool> isNewer, T fallback, string what, out string? problem)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(isNewer);
        problem = null;
        try
        {
            T result = read(path);
            copyBeforeSaving = File.Exists(path) && isNewer(File.ReadAllText(path));
            return result;
        }
        catch (Exception error) when (error is InvalidDataException || error is IOException || error is UnauthorizedAccessException)
        {
            string copy = KeepCopy("unreadable");
            mustNotReplace = copy.Length == 0;
            problem = "Your saved " + what + " could not be read (" + error.Message + "). "
                + (copy.Length > 0 ? "A copy of the file was kept as " + copy + "." : "The file was left as it is.");
            return fallback;
        }
    }

    /// <summary>Saves with the given writer, after the checks of the file header.</summary>
    /// <param name="write">Writes the file at the given path.</param>
    /// <exception cref="IOException">When the file must be left untouched, or cannot be written.</exception>
    public void SaveWith(Action<string> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        if (mustNotReplace)
        {
            throw new IOException("the saved file could not be read nor copied, so " + path + " is left untouched; your changes are kept until the app closes.");
        }

        if (copyBeforeSaving)
        {
            if (KeepCopy("newer").Length == 0)
            {
                throw new IOException("the file " + path + " was made by a newer version of Worldbuilder and could not be copied aside, so it is left untouched.");
            }

            copyBeforeSaving = false;
        }

        write(path);
    }

    // Copies the file beside itself, as "<name>.<why>-<date>.json"; returns
    // the copy's path, or "" when it could not be copied.
    private string KeepCopy(string why)
    {
        try
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            string copy = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path) ?? "", name + "." + why + "-" + stamp + ".json");
            File.Copy(path, copy, overwrite: false);
            return copy;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return "";
        }
    }
}
