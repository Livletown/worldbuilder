// MainWindowSaveAs.cs (subset 3.3 Interface)
//
// WHAT: the sixth part of the MainWindow class: "Save as". It shows the
// system's save dialog, with two kinds of file (plain map, compressed map),
// and makes sure the name ends the way the chosen kind needs.
//
// WHY THE ENDING IS FIXED HERE: whether a file is compressed is decided by
// its ending (".gz"), and the dialogs of Windows and macOS do not always
// add the ending of the kind picked. When the name had to be changed, the
// dialog's own "replace this file?" question was about ANOTHER name, so it
// is asked again for the new one.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace Worldbuilder.Presentation.Interface;

/// <summary>"Save as" of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The two kinds of file offered by "Save as" and accepted by "Open".
    private static readonly FilePickerFileType PlainMapType = new FilePickerFileType("Worldbuilder map")
    {
        Patterns = new[] { "*.map.json", "*.json" },
    };

    private static readonly FilePickerFileType CompressedMapType = new FilePickerFileType("Compressed Worldbuilder map (smaller, to send)")
    {
        Patterns = new[] { "*.map.json.gz", "*.gz" },
    };

    /// <summary>
    /// Gives a file name the ending its kind needs. Examples: ("Europe", false)
    /// gives "Europe.map.json"; ("Europe.map.json", true) gives "Europe.map.json.gz";
    /// ("Europe.map.json.gz", false) stays as typed (the ending was chosen on purpose).
    /// </summary>
    /// <param name="path">The path from the dialog.</param>
    /// <param name="compressed">True when the compressed kind was picked.</param>
    /// <returns>The path to save to.</returns>
    public static string WithMapEnding(string path, bool compressed)
    {
        ArgumentNullException.ThrowIfNull(path);
        bool endsGz = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase);
        bool endsJson = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
        if (compressed && !endsGz)
        {
            return endsJson ? path + ".gz" : path + ".map.json.gz";
        }

        if (!endsGz && !endsJson)
        {
            return path + ".map.json";
        }

        return path;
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
            SuggestedFileName = currentPath == null ? "My map.map.json" : Path.GetFileName(currentPath),
            DefaultExtension = "map.json",
            FileTypeChoices = new List<FilePickerFileType> { PlainMapType, CompressedMapType },
            ShowOverwritePrompt = true,
        };
        SaveFilePickerResult result = await StorageProvider.SaveFilePickerWithResultAsync(options);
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

        // SelectedFileType is null on systems that do not report it; the
        // name's own ending then decides.
        bool compressed = result.SelectedFileType?.Name == CompressedMapType.Name;
        string path = WithMapEnding(picked, compressed);
        if (path != picked && File.Exists(path))
        {
            int choice = await ChoiceDialog.AskAsync(this, "Replace the file?",
                Path.GetFileName(path) + " already exists. Replace it?", "Replace", "Cancel");
            if (choice != 0)
            {
                return false;
            }
        }

        return await SaveToFileAsync(path);
    }
}
