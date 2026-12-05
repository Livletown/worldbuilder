// MainWindowFileButtons.cs (subset 3.3 Interface)
//
// WHAT: the fifth part of the MainWindow class: what the Open, Save and
// "Save as" buttons, their shortcuts, and closing the window do; the two
// questions (unsaved changes, recovery after a crash) as dialogs; and what
// happens at start-up (a file given to the app, else the demo map, then the
// recovery offer).
//
// WHY SEPARATE FROM MainWindowFiles.cs: that file holds the rules (when to
// save, what is unsaved); this one holds the dialogs and buttons around
// them. Tests call the rules directly, without dialogs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using FantasyMap.Model.MapDocument;

namespace FantasyMap.Presentation.Interface;

/// <summary>File buttons, dialogs and start-up of the main window (see the file header).</summary>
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
    /// Asks about unsaved changes, if there are any, and saves if asked.
    /// </summary>
    /// <returns>True when the current map may be dropped (saved, or the user said "Don't save").</returns>
    public async Task<bool> ConfirmDropChangesAsync()
    {
        // Without file services (tests), nothing could be saved anyway.
        if (!HasUnsavedChanges || files == null)
        {
            return true;
        }

        string name = currentPath == null ? "this new map" : System.IO.Path.GetFileName(currentPath);
        UnsavedChoice choice = await AskToSaveChanges(name);
        if (choice == UnsavedChoice.Save)
        {
            return await SaveAsync();
        }

        return choice == UnsavedChoice.DontSave;
    }

    /// <summary>Saves to the current file, or asks for one ("Save as") when there is none.</summary>
    /// <returns>True when saved.</returns>
    public async Task<bool> SaveAsync()
    {
        return currentPath == null ? await SaveAsAsync() : await SaveToFileAsync(currentPath);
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
            SuggestedFileName = currentPath == null ? "My map.map.json" : System.IO.Path.GetFileName(currentPath),
            DefaultExtension = "map.json",
            FileTypeChoices = new List<FilePickerFileType> { PlainMapType, CompressedMapType },
            ShowOverwritePrompt = true,
        };
        IStorageFile? picked = await StorageProvider.SaveFilePickerAsync(options);
        string? path = picked?.TryGetLocalPath();
        if (picked == null)
        {
            return false; // the user cancelled
        }

        if (path == null)
        {
            MessageText.Text = "This place cannot be used for saving; pick a folder on this computer.";
            return false;
        }

        // A name typed without an ending gets the usual one.
        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase))
        {
            path += ".map.json";
        }

        return await SaveToFileAsync(path);
    }

    private async Task OpenWithDialogAsync()
    {
        if (files == null || !await ConfirmDropChangesAsync())
        {
            return;
        }

        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Open a map",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PlainMapType, CompressedMapType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        string? path = picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        if (path != null)
        {
            await OpenFileAsync(path);
        }
    }

    // Ctrl+O, Ctrl+S, Ctrl+Shift+S. "async void" is allowed only for
    // event handlers like this one; every error is turned into a message.
    private async void RunFileShortcut(bool open, bool saveAs)
    {
        try
        {
            if (open)
            {
                await OpenWithDialogAsync();
            }
            else if (saveAs)
            {
                await SaveAsAsync();
            }
            else
            {
                await SaveAsync();
            }
        }
        catch (Exception problem)
        {
            MessageText.Text = "Something went wrong: " + problem.Message;
        }
    }

    private void OnOpenClick(object? sender, RoutedEventArgs e)
    {
        RunFileShortcut(open: true, saveAs: false);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs e)
    {
        RunFileShortcut(open: false, saveAs: false);
    }

    private void OnSaveAsClick(object? sender, RoutedEventArgs e)
    {
        RunFileShortcut(open: false, saveAs: true);
    }

    // Closing the window: ask about unsaved changes first. The closing is
    // put on hold (Cancel), the question asked, then the window closed again.
    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (closeConfirmed || files == null)
        {
            autosaveTimer.Stop();
            return;
        }

        if (!HasUnsavedChanges && autosaveQueue.IsCompleted)
        {
            // The usual case: nothing to ask, nothing running.
            autosaveTimer.Stop();
            files.ForgetAutosave();
            return;
        }

        e.Cancel = true;
        try
        {
            if (!await ConfirmDropChangesAsync())
            {
                return;
            }

            autosaveTimer.Stop();
            if (files != null)
            {
                IMapFiles service = files;
                QueueAutosaveWork(() => Task.Run(service.ForgetAutosave));
            }

            await autosaveQueue;
        }
        catch (Exception problem)
        {
            MessageText.Text = "Something went wrong: " + problem.Message;
            return;
        }

        closeConfirmed = true;
        Close();
    }

    // Start-up: the file given to the app, else the demo map; then the offer
    // to recover a map left by a crash.
    private async Task StartUpAsync(string? startupFile)
    {
        bool opened = startupFile != null && await OpenFileAsync(startupFile);
        if (!opened)
        {
            await ShowDemoMapAsync();
        }

        await OfferRecoveryAsync();
        autosaveTimer.Start();
    }

    /// <summary>Offers the newest map left by a crash, if any (older ones are offered at later starts).</summary>
    /// <returns>A task that ends when the user answered and the map is shown.</returns>
    public async Task OfferRecoveryAsync()
    {
        if (files == null)
        {
            return;
        }

        IReadOnlyList<RecoverableMap> left = files.FindRecoverable();
        if (left.Count == 0)
        {
            return;
        }

        RecoverableMap newest = left[0];
        bool? answer = await AskToRecover(newest);
        if (answer == null)
        {
            return; // no answer (dialog closed): kept for the next start
        }

        if (answer == false)
        {
            files.DiscardRecoverable(newest);
            return;
        }

        try
        {
            MapWithImage content = await files.RecoverAsync(newest);
            ShowMapFromFile(content);
            currentPath = newest.OriginalPath;
            savedChangeCount = -1;     // recovered changes are not saved yet...
            autosavedChangeCount = -1; // ...nor autosaved by this app
            AutosaveNow();             // this app's own copy first...
            await autosaveQueue;
            files.DiscardRecoverable(newest); // ...then the old one can go
            UpdateButtons();
            MessageText.Text = "Map recovered. Save it to keep it.";
        }
        catch (Exception problem)
        {
            MessageText.Text = "The map could not be recovered (it is kept for the next start). " + problem.Message;
        }
    }

    private async Task<UnsavedChoice> AskToSaveChangesWithDialogAsync(string mapName)
    {
        int choice = await ChoiceDialog.AskAsync(this, "Unsaved changes",
            "Save the changes to " + mapName + "? Without saving, they are lost.", "Save", "Don't save", "Cancel");
        return choice == 0 ? UnsavedChoice.Save : choice == 1 ? UnsavedChoice.DontSave : UnsavedChoice.Cancel;
    }

    private async Task<bool?> AskToRecoverWithDialogAsync(RecoverableMap map)
    {
        string which = map.OriginalPath == null ? "a map never saved" : System.IO.Path.GetFileName(map.OriginalPath);
        int choice = await ChoiceDialog.AskAsync(this, "Recover a map",
            "Worldbuilder did not close normally. Recover " + which + ", autosaved at " + map.SavedAt.ToString("g") + "?",
            "Recover", "Delete it");
        return choice == 0 ? true : choice == 1 ? false : null;
    }
}
