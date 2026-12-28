// MainWindowFileButtons.cs (subset 3.3 Interface)
//
// WHAT: the fifth part of the MainWindow class: what the Open, Save and
// "Save as" buttons, their shortcuts, and closing the window do; the two
// questions (unsaved changes, recovery after a crash) as dialogs; and what
// happens at start-up (a file given to the app, else what the settings say,
// then the recovery offer).
//
// WHY SEPARATE FROM MainWindowFiles.cs: that file holds the rules (when to
// save, what is unsaved); this one holds the dialogs and buttons around
// them. Tests call the rules directly, without dialogs. "Save as" has its
// own file, MainWindowSaveAs.cs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>File buttons, dialogs and start-up of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>
    /// Asks about unsaved changes, if there are any, and saves if asked.
    /// </summary>
    /// <returns>True when the current map may be dropped (saved, or the user said "Don't save").</returns>
    public async Task<bool> ConfirmDropChangesAsync()
    {
        SaveAllTypedText();  // typing in the history panel, the Characters or Lineages window counts as a change

        // Without file services (tests), nothing could be saved anyway.
        // A loop, because drawing can go on while a large map is written: what
        // was drawn meanwhile is not in the file, so the question comes again.
        while (HasUnsavedChanges && files != null)
        {
            string name = currentPath == null ? "this new map" : System.IO.Path.GetFileName(currentPath);
            UnsavedChoice choice = await AskToSaveChanges(name);
            if (choice != UnsavedChoice.Save)
            {
                return choice == UnsavedChoice.DontSave;
            }

            if (!await SaveAsync())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Saves to the current file, or asks for one ("Save as") when there is none.</summary>
    /// <returns>True when saved.</returns>
    public async Task<bool> SaveAsync()
    {
        return currentPath == null ? await SaveAsAsync() : await SaveToFileAsync(currentPath);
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
            FileTypeFilter = new List<FilePickerFileType> { AnyMapType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await WhileFileWindowAsync(StorageProvider.OpenFilePickerAsync(options));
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
        SaveAllTypedText();  // typing still in a box counts as an unsaved change, so the app asks before closing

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
        if (closeAsked)
        {
            return; // the question is already on screen: one is enough
        }

        closeAsked = true;
        try
        {
            if (!await ConfirmDropChangesAsync())
            {
                closeAsked = false;
                return;
            }

            await CloseWithoutAskingAsync();
        }
        catch (Exception problem)
        {
            closeAsked = false;
            MessageText.Text = "Something went wrong: " + problem.Message;
        }
    }

    // Closes the window once the question about unsaved changes is answered:
    // the recovery copy goes first, or the next start would offer it.
    private async Task CloseWithoutAskingAsync()
    {
        autosaveTimer.Stop();
        if (files != null)
        {
            IMapFiles service = files;
            QueueAutosaveWork(() => Task.Run(service.ForgetAutosave));
        }

        await autosaveQueue;
        closeConfirmed = true;
        Close();
    }

    // Start-up: the file given to the app, else the map the settings choose; then the offer
    // to recover a map left by a crash. A given file that cannot be opened is not
    // replaced by the last map, which could be taken for it.
    private async Task StartUpAsync(string? startupFile)
    {
        bool opened = startupFile != null && await OpenFileAsync(startupFile);
        AppPreferences now = preferences.Current;
        if (startupFile == null && now.StartWith == StartMap.LastMap && now.RecentMaps.Count > 0 && System.IO.File.Exists(now.RecentMaps[0]))
        {
            opened = await OpenFileAsync(now.RecentMaps[0]);
        }

        if (!opened && now.StartWith == StartMap.EmptyMap)
        {
            StartEmptyMap();
            PickTool(ToolChoice.Draw);
        }
        else if (!opened)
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
            savedChangeCount = -1; // recovered changes are not saved yet
            UpdateButtons();

            // This app's own copy first; only once it is safely written may
            // the old one go. If writing fails, the old copy stays.
            if (await AutosaveForRecoveryAsync())
            {
                files.DiscardRecoverable(newest);
                MessageText.Text = "Map recovered. Save it to keep it.";
            }
            else
            {
                MessageText.Text = "Map recovered, but it could not be autosaved again: the old copy is kept. Save it now.";
            }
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
