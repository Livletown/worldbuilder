// LineageNumbersPanelFiles.cs (subset 3.3 Interface)
//
// WHAT: another part of the LineageNumbersPanel class ("partial
// class"): the buttons "Export presets..." and "Import presets..." (spec
// 5.3: give presets to friends or to another computer), as in the Name
// lists window. Export writes EVERY preset to one file; Import adds the
// file's presets, and a name already used is kept beside the old one as
// "Elves (2)", so nothing the user had is replaced.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Export and Import buttons of the presets (see the file header).</summary>
public sealed partial class LineageNumbersPanel
{
    private static readonly FilePickerFileType PresetsType = new FilePickerFileType("Worldbuilder dynasty presets") { Patterns = new[] { "*.json" } };

    /// <summary>Writes every preset to a file (Export without the file dialog; used by tests).</summary>
    /// <param name="path">The file to write.</param>
    /// <returns>The message shown in the window.</returns>
    internal string ExportTo(string path)
    {
        string? problem = session.Presets.Export(path, session.Presets.Presets);
        return Say(problem ?? CountWords.Of(session.Presets.Presets.Presets.Count, "preset") + " exported.");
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
        return Say(problem ?? (session.Presets.Presets.Presets.Count - before) + " presets imported.");
    }

    private async Task ExportWithDialogAsync()
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export the dynasty presets",
            SuggestedFileName = "presets.worldbuilder-lineage-presets.json",
            DefaultExtension = "json",
            FileTypeChoices = new List<FilePickerFileType> { PresetsType },
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await TopLevel.GetTopLevel(this)!.StorageProvider.SaveFilePickerAsync(options);
        string? path = file?.TryGetLocalPath();
        if (file != null && path == null)
        {
            Say("This place cannot be used; pick a folder on this computer.");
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
            Title = "Import dynasty presets",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PresetsType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await TopLevel.GetTopLevel(this)!.StorageProvider.OpenFilePickerAsync(options);
        string? path = picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        if (path != null)
        {
            ImportFrom(path);
        }
    }
}
