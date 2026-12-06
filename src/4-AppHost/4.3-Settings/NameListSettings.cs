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
// A SETTINGS FILE THAT CANNOT BE READ (damaged, or written by a much newer
// app) is first copied beside itself as "name-lists.unreadable-<date>.json",
// so the user's lists can be recovered, and the app starts with no lists
// and says why. When the copy cannot be made, the file is NEVER replaced
// while the app runs (Save refuses, with the reason).
//
// A FILE OF A NEWER MINOR VERSION (a newer app on this computer) is read,
// but this app does not know its newer fields and would write them away:
// it is copied aside the same way ("name-lists.newer-<date>.json") before
// this app first saves over it.

using System;
using System.Globalization;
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

    private readonly string path;
    private bool mustNotReplace;  // true: the file could not be read nor copied aside
    private bool copyBeforeSaving;  // true: a newer app's file, copied aside before the first save

    /// <summary>Keeps the lists in a folder.</summary>
    /// <param name="appFolder">The app's own folder (AppFolders.AppData() in 4.2); created when first saving.</param>
    public NameListSettings(string appFolder)
    {
        ArgumentException.ThrowIfNullOrEmpty(appFolder);
        path = Path.Combine(appFolder, FileName);
    }

    /// <inheritdoc/>
    public NameLibrary Load(out string? problem)
    {
        problem = null;
        try
        {
            NameLibrary library = NameListsFile.Load(path);
            copyBeforeSaving = File.Exists(path) && NameListsFile.IsNewerThanThisApp(File.ReadAllText(path));
            return library;
        }
        catch (Exception error) when (error is InvalidDataException || error is IOException || error is UnauthorizedAccessException)
        {
            string copy = KeepCopy("unreadable");
            mustNotReplace = copy.Length == 0;
            problem = "Your saved name lists could not be read (" + error.Message + "). "
                + (copy.Length > 0 ? "A copy of the file was kept as " + copy + "." : "The file was left as it is.");
            return NameLibrary.Empty;
        }
    }

    /// <inheritdoc/>
    public void Save(NameLibrary library)
    {
        if (mustNotReplace)
        {
            throw new IOException("the saved lists could not be read nor copied, so the file " + path + " is left untouched; your lists are kept until the app closes.");
        }

        if (copyBeforeSaving)
        {
            if (KeepCopy("newer").Length == 0)
            {
                throw new IOException("the file " + path + " was made by a newer version of Worldbuilder and could not be copied aside, so it is left untouched.");
            }

            copyBeforeSaving = false;
        }

        NameListsFile.Save(path, library);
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

    // Copies the settings file beside itself, as "name-lists.<why>-<date>.json";
    // returns the copy's path, or "" when it could not be copied.
    private string KeepCopy(string why)
    {
        try
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
            string copy = Path.Combine(Path.GetDirectoryName(path) ?? "", "name-lists." + why + "-" + stamp + ".json");
            File.Copy(path, copy, overwrite: false);
            return copy;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            return "";
        }
    }
}
