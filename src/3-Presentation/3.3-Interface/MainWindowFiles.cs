// MainWindowFiles.cs (subset 3.3 Interface)
//
// WHAT: the fourth part of the MainWindow class: Open, Save, Save as, the
// "unsaved changes" question, autosave every few minutes, and the offer to
// recover a map after a crash. The files themselves are handled by
// IMapFiles (given by the app host); this part only decides WHEN.
//
// WHY THESE RULES (common practice in editors [established]):
//   - Unsaved changes are never dropped silently: New, Demo map, Open and
//     closing the window ask first.
//   - Autosave writes to a private recovery folder, never over the user's
//     file, and only when something changed since the last save.
//   - Each save takes a snapshot of the map on this thread (fast), then
//     writes in the background: drawing can go on meanwhile.
//   - Autosaves run one after the other (a queue), so an old, slow autosave
//     can never overwrite a newer one or a deletion.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The answer to "save the changes?".</summary>
public enum UnsavedChoice
{
    /// <summary>Save, then go on.</summary>
    Save,

    /// <summary>Go on without saving: the changes are lost.</summary>
    DontSave,

    /// <summary>Stop: keep editing.</summary>
    Cancel,
}

/// <summary>Opening, saving and autosaving in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>How often the map is autosaved when it has unsaved changes.</summary>
    public static readonly TimeSpan AutosaveInterval = TimeSpan.FromMinutes(2);

    private readonly IMapFiles? files;
    private readonly DispatcherTimer autosaveTimer = new DispatcherTimer { Interval = AutosaveInterval };
    private string? currentPath;
    private long savedChangeCount;
    private long autosavedChangeCount;
    private Task autosaveQueue = Task.CompletedTask;
    private bool closeConfirmed;
    private bool closeAsked;
    private bool saving;

    /// <summary>The file the map was opened from or last saved to, or null.</summary>
    public string? CurrentPath
    {
        get { return currentPath; }
    }

    /// <summary>True when the map changed since it was opened or last saved.</summary>
    public bool HasUnsavedChanges
    {
        get { return session != null && session.Editor.ChangeCount != savedChangeCount; }
    }

    /// <summary>Asks "save the changes?" (a dialog; tests replace it). Its input is the map's name.</summary>
    public Func<string, Task<UnsavedChoice>> AskToSaveChanges { get; set; }

    /// <summary>
    /// Asks "recover this map?" after a crash (a dialog; tests replace it).
    /// Answers: true = recover, false = delete it, null = no answer (kept for the next start).
    /// </summary>
    public Func<RecoverableMap, Task<bool?>> AskToRecover { get; set; }

    /// <summary>A task that ends when every autosave asked so far is finished (used by tests).</summary>
    public Task AutosaveFinished
    {
        get { return autosaveQueue; }
    }

    /// <summary>Opens a map file in place of the current map (without asking about unsaved changes).</summary>
    /// <param name="path">The file.</param>
    /// <returns>True when opened; false with a message in the window when not.</returns>
    public async Task<bool> OpenFileAsync(string path)
    {
        if (files == null)
        {
            return false;
        }

        MessageText.Text = "Opening " + System.IO.Path.GetFileName(path) + "...";
        try
        {
            MapWithImage content = await files.OpenAsync(path);
            ShowMapFromFile(content);
            currentPath = path;
            UpdateTitle();
            MessageText.Text = (content.IsImageMissing
                ? "Opened. Its background image \"" + content.Map.Background!.FileName + "\" was not found beside the map file."
                : "Opened " + System.IO.Path.GetFileName(path) + ".") + MissingFlagsNote();
            return true;
        }
        catch (Exception problem)
        {
            MessageText.Text = "The map could not be opened. " + problem.Message;
            return false;
        }
    }

    /// <summary>Saves the map to a file ("Save as" without the dialog). Ends with ".gz": compressed.</summary>
    /// <param name="path">The file to create or replace.</param>
    /// <returns>True when saved; false with a message in the window when not.</returns>
    public async Task<bool> SaveToFileAsync(string path)
    {
        if (files == null || session == null)
        {
            return false;
        }

        SaveAllTypedText();  // typing in the history panel, the Characters or Lineages window goes into the file

        if (saving)
        {
            // Two saves at once could finish in the wrong order.
            MessageText.Text = "A save is already running; try again in a moment.";
            return false;
        }

        EditingSession savedSession = session;
        long changeCount = session.Editor.ChangeCount;
        MapWithImage snapshot = new MapWithImage(session.Editor.ToDocument(), backgroundBytes, otherBytes, session.Flags.Bytes);
        MessageText.Text = "Saving...";
        saving = true;
        try
        {
            await files.SaveAsync(snapshot, path);
        }
        catch (Exception problem)
        {
            MessageText.Text = "The map could not be saved; the file on disk is unchanged. " + problem.Message;
            return false;
        }
        finally
        {
            saving = false;
        }

        if (session != savedSession)
        {
            // Another map was opened while this one was being written: the
            // file is saved, but the window now shows a different map.
            return true;
        }

        currentPath = path;
        savedChangeCount = changeCount;
        if (!HasUnsavedChanges)
        {
            // Saved as it is now: the recovery copy is no longer needed.
            autosavedChangeCount = changeCount;
            QueueAutosaveWork(() => Task.Run(files.ForgetAutosave));
        }

        UpdateTitle();
        MessageText.Text = "Saved " + System.IO.Path.GetFileName(path) + ".";
        return true;
    }

    /// <summary>Copies the map to the recovery folder now, if it has unsaved changes not yet autosaved.</summary>
    public void AutosaveNow()
    {
        HistoryPane.SaveTypedText();  // a long piece of history typing is protected by autosave too

        if (files == null || session == null || !HasUnsavedChanges || session.Editor.ChangeCount == autosavedChangeCount)
        {
            return;
        }

        IMapFiles service = files;
        string? original = currentPath;
        autosavedChangeCount = session.Editor.ChangeCount;
        MapWithImage snapshot = new MapWithImage(session.Editor.ToDocument(), backgroundBytes, otherBytes, session.Flags.Bytes);
        QueueAutosaveWork(async () =>
        {
            try
            {
                await service.AutosaveAsync(snapshot, original);
            }
            catch (Exception problem)
            {
                MessageText.Text = "Autosave failed (your map is still open, save it yourself): " + problem.Message;
            }
        });
    }

    // After a recovery: writes this app's own autosaved copy at once and
    // says whether it is safely written (the old copy may then be deleted).
    private async Task<bool> AutosaveForRecoveryAsync()
    {
        if (files == null || session == null)
        {
            return false;
        }

        IMapFiles service = files;
        string? original = currentPath;
        autosavedChangeCount = session.Editor.ChangeCount;
        MapWithImage snapshot = new MapWithImage(session.Editor.ToDocument(), backgroundBytes, otherBytes, session.Flags.Bytes);
        bool written = false;
        QueueAutosaveWork(async () =>
        {
            try
            {
                await service.AutosaveAsync(snapshot, original);
                written = true;
            }
            catch (Exception)
            {
                // Reported by the caller (written stays false).
            }
        });
        await autosaveQueue;
        return written;
    }

    // Shows a map that came from a file (opened or recovered).
    private void ShowMapFromFile(MapWithImage content)
    {
        MapEditor editor = new MapEditor(content.Map);
        StartSession(editor, content.ImageBytes, content.OtherImageBytes);

        // The flags' pictures (format 1.20); bytes that are not a picture are not kept.
        session!.Flags.AddAll(content.FlagBytes);
        if (editor.Map.ProvinceCount == 0)
        {
            // Nothing to fit the view on: show the background, or the usual area.
            // A turned picture (0.43.0): the box round its turned corners.
            BackgroundImage? image = content.Map.Background;
            MapArea.FitArea(image == null ? EmptyMapArea : new BackgroundFrame(image.Area, image.AngleDegrees).Bounds());
        }

        StatusText.Text = $"{editor.Map.ProvinceCount:N0} provinces.";
    }

    // " 2 flag pictures were not found beside the map file or could not be shown." (or "" when every flag the map uses has its picture).
    private string MissingFlagsNote()
    {
        if (session == null)
        {
            return "";
        }

        HashSet<string> missing = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateFlag flag in session.Editor.Characters.Flags)
        {
            if (session.Flags.Find(flag.FileName) == null)
            {
                missing.Add(flag.FileName);
            }
        }

        return missing.Count == 0
            ? ""
            : " " + missing.Count + (missing.Count == 1 ? " flag picture was" : " flag pictures were") + " not found beside the map file or could not be shown.";
    }

    // A new map in the window: no file yet, nothing unsaved, nothing to
    // recover. Called by StartSession.
    private void ForgetFile()
    {
        currentPath = null;
        savedChangeCount = 0;
        autosavedChangeCount = 0;
        if (files != null)
        {
            IMapFiles service = files;
            QueueAutosaveWork(() => Task.Run(service.ForgetAutosave));
        }

        UpdateTitle();
    }

    // Runs work after every autosave work asked before it has finished.
    private void QueueAutosaveWork(Func<Task> work)
    {
        autosaveQueue = RunAfter(autosaveQueue, work);
    }

    private static async Task RunAfter(Task previous, Func<Task> work)
    {
        try
        {
            await previous;
        }
        catch (Exception)
        {
            // The earlier work reported its own problem; this one still runs.
        }

        await work();
    }

    private void UpdateTitle()
    {
        string name = currentPath == null ? "Untitled map" : System.IO.Path.GetFileName(currentPath);
        string viewMode = InViewMode ? " (view mode)" : "";  // MainWindowViewMode.cs
        Title = (HasUnsavedChanges ? "* " : "") + name + viewMode + " - Worldbuilder";
    }
}
