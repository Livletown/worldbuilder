// NameListsWindowFiles.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): the
// buttons Export... and Import... (spec 5.3: give lists to friends or to
// another computer).
//   - Export writes EVERY list to one file ("names.worldbuilder-names.json");
//   - Import adds the file's lists; a list whose name is already used is
//     kept beside the old one as "Runian names (2)" (NameLibrary.WithImported),
//     so nothing the user had is replaced.
//
// WHY ALL LISTS AT ONCE (inferred): simpler, and a friend who receives
// lists they do not want can remove them; a later version can add
// "export the selected list" if wanted.

using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Export and Import buttons of the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow
{
    private static readonly FilePickerFileType NamesType = new FilePickerFileType("Worldbuilder name lists") { Patterns = new[] { "*.json" } };

    private Control MakeFileButtons()
    {
        Button export = new Button { Content = "Export..." };
        ToolTip.SetTip(export, "Write every list to a file, to give to a friend or another computer.");
        export.Click += async (sender, e) => await ExportWithDialogAsync();
        Button import = new Button { Content = "Import..." };
        ToolTip.SetTip(import, "Add the lists of a file made by Export. A list with a name already used is kept beside yours, as 'name (2)'.");
        import.Click += async (sender, e) => await ImportWithDialogAsync();
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        row.Children.Add(export);
        row.Children.Add(import);
        return row;
    }

    /// <summary>Adds the lists read from a file (Import without the file dialog; used by tests).</summary>
    /// <param name="path">The file made by Export.</param>
    /// <returns>The message shown in the window.</returns>
    public string ImportFrom(string path)
    {
        NameLibrary? read = keeper.Import(path, out string? problem);
        if (read == null)
        {
            statusText.Text = problem ?? "";
            return statusText.Text;
        }

        ReadBoxes();
        working = working.WithImported(read.Lists);
        FillLists(working.Lists.Count > 0 ? (shownList ?? working.Lists[0].Name) : null);
        statusText.Text = read.Lists.Count + (read.Lists.Count == 1 ? " list imported." : " lists imported.");
        return statusText.Text;
    }

    /// <summary>Writes every list to a file (Export without the file dialog; used by tests).</summary>
    /// <param name="path">The file to write.</param>
    /// <returns>The message shown in the window.</returns>
    public string ExportTo(string path)
    {
        ReadBoxes();
        string? problem = keeper.Export(path, working);
        statusText.Text = problem ?? working.Lists.Count + (working.Lists.Count == 1 ? " list exported." : " lists exported.");
        return statusText.Text;
    }

    private async Task ExportWithDialogAsync()
    {
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export the name lists",
            SuggestedFileName = "names.worldbuilder-names.json",
            DefaultExtension = "json",
            FileTypeChoices = new List<FilePickerFileType> { NamesType },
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
            Title = "Import name lists",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { NamesType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        string? path = picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        if (path != null)
        {
            ImportFrom(path);
        }
    }
}
