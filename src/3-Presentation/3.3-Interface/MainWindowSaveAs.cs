// MainWindowSaveAs.cs (subset 3.3 Interface)
//
// WHAT: the sixth part of the MainWindow class: "Save as". It shows the
// system's save dialog, with three kinds of file, and makes sure the name
// ends the way the chosen kind needs:
//   .worldmap      everything in one file (0.65.0), offered first;
//   .map.json      a text anyone can read, the pictures as files beside it;
//   .map.json.gz   the same, compressed.
//
// "SAVE" KEEPS THE KIND of the file that was opened: an old map is never
// turned into another kind of file without being asked.
//
// WHY THE ENDING IS FIXED HERE: the kind of a file is decided by its ending,
// and the dialogs of Windows and macOS do not always add the ending of the
// kind picked. When the name had to be changed, the dialog's own "replace
// this file?" question was about ANOTHER name, so it is asked again for the
// new one.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace Worldbuilder.Presentation.Interface;

/// <summary>"Save as" of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>The ending of a map in one file.</summary>
    public const string OneFileEnding = ".worldmap";

    private const string TextEnding = ".map.json";
    private const string CompressedEnding = ".map.json.gz";

    // The kinds "Open" accepts, on one line of its dialog.
    private static readonly FilePickerFileType AnyMapType = new FilePickerFileType("Worldbuilder map")
    {
        Patterns = new[] { "*" + OneFileEnding, "*.map.json", "*.json", "*.map.json.gz", "*.gz" },
    };

    // The kinds "Save as" offers.
    private static readonly FilePickerFileType OneFileType = new FilePickerFileType("World map: one file")
    {
        Patterns = new[] { "*" + OneFileEnding },
    };

    private static readonly FilePickerFileType TextType = new FilePickerFileType("Text map, pictures beside it")
    {
        Patterns = new[] { "*.map.json" },
    };

    private static readonly FilePickerFileType CompressedType = new FilePickerFileType("Compressed text map, pictures beside it")
    {
        Patterns = new[] { "*.map.json.gz" },
    };

    // Everything a map's file name may end with. ".map" alone is what stays of ".map.json".
    private static readonly string[] KnownEndings = { OneFileEnding, ".gz", ".json", ".map" };

    /// <summary>
    /// Gives a file name the ending its kind needs, in place of any other map
    /// ending. Examples: ("Europe", ".worldmap") gives "Europe.worldmap";
    /// ("Europe.worldmap", ".map.json") gives "Europe.map.json"; so does
    /// ("Europe.worldmap.map.json", ".map.json"), which a dialog may make.
    /// </summary>
    /// <param name="path">The path from the dialog.</param>
    /// <param name="kind">The ending of the kind picked, or null when the dialog
    /// did not say: the name's own ending then decides, and one file without any.</param>
    /// <returns>The path to save to.</returns>
    public static string WithMapEnding(string path, string? kind)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (kind == null)
        {
            kind = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ? CompressedEnding
                : path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? TextEnding : OneFileEnding;
        }

        string result = Path.Combine(Path.GetDirectoryName(path) ?? "", MapNameOf(Path.GetFileName(path)) + kind);

        // "Europe.WorldMap" is the same file on Windows and macOS: kept as typed.
        return string.Equals(result, path, StringComparison.OrdinalIgnoreCase) ? path : result;
    }

    /// <summary>A map file's name without its ending: "my.world.map.json.gz" gives "my.world".</summary>
    /// <param name="fileName">The name, without folder.</param>
    /// <returns>The map's name.</returns>
    public static string MapNameOf(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        string name = fileName;
        bool found = true;
        while (found)
        {
            found = false;
            foreach (string ending in KnownEndings)
            {
                if (name.Length > ending.Length && name.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
                {
                    name = name.Substring(0, name.Length - ending.Length);
                    found = true;
                }
            }
        }

        return name;
    }

    // The path to write to after a save dialog, or null when the user keeps
    // the file that is there: the dialog asked about the name as typed only.
    private async Task<string?> CheckedPathAsync(string picked, string? kind)
    {
        string path = WithMapEnding(picked, kind);
        if (path != picked && File.Exists(path))
        {
            int choice = await ChoiceDialog.AskAsync(this, "Replace the file?",
                Path.GetFileName(path) + " already exists. Replace it?", "Replace", "Cancel");
            if (choice != 0)
            {
                return null;
            }
        }

        return path;
    }

    // The ending of the kind picked, or null on systems that do not report it.
    private static string? EndingOf(FilePickerFileType? picked)
    {
        if (picked == null)
        {
            return null;
        }

        return picked.Name == CompressedType.Name ? CompressedEnding : picked.Name == TextType.Name ? TextEnding : OneFileEnding;
    }

    private async Task<bool> SaveAsAsync()
    {
        if (files == null || session == null)
        {
            return false;
        }

        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Save the map",
            SuggestedFileName = (currentPath == null ? "My map" : MapNameOf(Path.GetFileName(currentPath))) + OneFileEnding,
            DefaultExtension = "worldmap",
            FileTypeChoices = new List<FilePickerFileType> { OneFileType, TextType, CompressedType },
            ShowOverwritePrompt = true,
        };
        SaveFilePickerResult result = await WhileFileWindowAsync(StorageProvider.SaveFilePickerWithResultAsync(options));
        if (result.File == null)
        {
            return false; // the user cancelled
        }

        string? picked = result.File.TryGetLocalPath();
        if (picked == null)
        {
            MessageText.Text = "This place cannot be used for saving; pick a folder on this computer.";
            return false;
        }

        string? path = await CheckedPathAsync(picked, EndingOf(result.SelectedFileType));
        return path != null && await SaveToFileAsync(path);
    }
}
