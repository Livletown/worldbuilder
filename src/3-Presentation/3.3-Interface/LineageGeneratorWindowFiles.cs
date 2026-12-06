// LineageGeneratorWindowFiles.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageGeneratorWindow class ("partial
// class"): the buttons "Export presets..." and "Import presets..." (spec
// 5.3: give presets to friends or to another computer), as in the Name
// lists window. Export writes EVERY preset to one file; Import adds the
// file's presets, and a name already used is kept beside the old one as
// "Elves (2)", so nothing the user had is replaced.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Export and Import buttons of the Generate family window (see the file header).</summary>
public sealed partial class LineageGeneratorWindow
{
    private static readonly FilePickerFileType PresetsType = new FilePickerFileType("Worldbuilder lineage presets") { Patterns = new[] { "*.json" } };

    /// <summary>Writes every preset to a file (Export without the file dialog; used by tests).</summary>
    /// <param name="path">The file to write.</param>
    /// <returns>The message shown in the window.</returns>
    internal string ExportTo(string path)
    {
        string? problem = session.Presets.Export(path, session.Presets.Presets);
        statusText.Text = problem ?? session.Presets.Presets.Presets.Count + " presets exported.";
        return statusText.Text;
    }

    /// <summary>Adds the presets of a file (Import without the file dialog; used by tests).</summary>
    /// <param name="path">The file made by Export.</param>
    /// <returns>The message shown in the window.</returns>
    internal string ImportFrom(string path)
    {
        string? shown = presetChoice.SelectedItem as string;
        int before = session.Presets.Presets.Presets.Count;
        string? problem = session.Presets.Import(path);
        FillPresetChoice(shown);
        statusText.Text = problem ?? (session.Presets.Presets.Presets.Count - before) + " presets imported.";
        return statusText.Text;
    }

    private async Task ExportWithDialogAsync()
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export the lineage presets",
            SuggestedFileName = "presets.worldbuilder-lineage-presets.json",
            DefaultExtension = "json",
            FileTypeChoices = new List<FilePickerFileType> { PresetsType },
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await StorageProvider.SaveFilePickerAsync(options);
        string? path = file?.TryGetLocalPath();
        if (file != null && path == null)
        {
            statusText.Text = "This place cannot be used; pick a folder on this computer.";
        }
        else if (path != null)
        {
            ExportTo(path);
        }
    }

    private async Task ImportWithDialogAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Import lineage presets",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PresetsType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        string? path = picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        if (path != null)
        {
            ImportFrom(path);
        }
    }
}
