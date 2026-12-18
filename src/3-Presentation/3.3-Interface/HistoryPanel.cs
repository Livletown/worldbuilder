// HistoryPanel.cs (subset 3.3 Interface)
//
// WHAT: the HISTORY PANEL (0.46.0, the project owner's request of
// 9 December 2026): a panel under the map, half of the height by default
// (the line between them can be dragged), hidden until View > "Show the
// history text" (F4) or the "History text" button opens it:
//   ┌──────────────────────────────────────────────────────────────┐
//   │ Year 1066   [B] [I] [U] [• List]   (This date) (All dates)  × │
//   ├──────────────────────────────────────────────────────────────┤
//   │ The king died in the spring.                                 │
//   │ • Riots in the north                                         │
//   │     • The bishop flees                                       │
//   └──────────────────────────────────────────────────────────────┘
// "This date" (the owner's choice A): the text of the date the map shows,
// typed in HistoryEditorBox.cs; showing another date shows its text.
// "All dates" (the owner's option C): every date's text one after the
// other, the map's date marked; a click on a date's name shows the map at
// that date (HistoryChronicleView.cs).
//
// WHEN TYPING BECOMES PART OF THE MAP: when the author leaves the text
// (the map is clicked, another date is shown, the panel is closed or
// switched to "All dates"), or before the map is saved or dropped
// (SaveTypedText, called by the main window). The text then goes to the
// map as ONE command (SetHistoryNoteCommand), one Ctrl+Z on the map. While
// typing, Ctrl+Z in the text takes back typing (TypingUndo.cs).
//
// The panel remembers the date whose text it shows (shownKey), so a text
// always goes to its own date, even when the map already shows another.
// No links to provinces or states (the owner's choice: "none for now").

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The history panel under the map (see the file header).</summary>
public sealed partial class HistoryPanel : UserControl
{
    /// <summary>The words shown for the text before the first date.</summary>
    public const string BeforeFirstDateName = "Before the first date";

    private readonly HistoryEditorBox box = new HistoryEditorBox();
    private readonly HistoryChronicleView chronicle = new HistoryChronicleView();
    private readonly TextBlock dateName = new TextBlock { FontWeight = FontWeight.SemiBold, FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
    private readonly ToggleButton boldButton = StyleButton("B", "Bold (Ctrl+B)");
    private readonly ToggleButton italicButton = StyleButton("I", "Italic (Ctrl+I)");
    private readonly ToggleButton underlineButton = StyleButton("U", "Underline (Ctrl+U)");
    private readonly Button bulletButton = new Button { Content = "• List", Focusable = false };
    private readonly RadioButton thisDateButton = new RadioButton { Content = "This date", GroupName = "HistoryView", IsChecked = true, Focusable = false };
    private readonly RadioButton allDatesButton = new RadioButton { Content = "All dates", GroupName = "HistoryView", Focusable = false };
    private readonly Button closeButton = new Button { Content = "×", Focusable = false, Padding = new Avalonia.Thickness(8, 2) };

    private MapEditor? editor;

    // The key of the text in the box (a date's ID or HistoryNotes.BeforeFirstDate).
    private string shownKey = HistoryNotes.BeforeFirstDate;

    // True while the box's typing is handed to the map (no second hand-over meanwhile).
    private bool saving;

    /// <summary>Creates the panel, with no map.</summary>
    public HistoryPanel()
    {
        ToolTip.SetTip(bulletButton, "Bullets on the selected lines (or type \"- \" at the start of a line; Tab moves a bullet right)");
        ToolTip.SetTip(thisDateButton, "The text of the date the map shows");
        ToolTip.SetTip(allDatesButton, "Every date's text, one after the other; click a date to show the map at it");
        ToolTip.SetTip(closeButton, "Hide the history text (View > Show the history text, F4)");
        boldButton.Click += (sender, e) => box.ToggleStyle(TextStyle.Bold);
        italicButton.Click += (sender, e) => box.ToggleStyle(TextStyle.Italic);
        underlineButton.Click += (sender, e) => box.ToggleStyle(TextStyle.Underline);
        bulletButton.Click += (sender, e) => box.ToggleBullets();
        thisDateButton.IsCheckedChanged += (sender, e) => ShowMode();
        allDatesButton.IsCheckedChanged += (sender, e) => ShowMode();
        closeButton.Click += (sender, e) => CloseRequested?.Invoke(this, EventArgs.Empty);
        box.TypingStyleChanged += (sender, e) => ShowStyleButtons();
        box.Editor.TextArea.LostFocus += (sender, e) => SaveTypedText();
        chronicle.DateClicked += (sender, dateId) => editor?.ShowDate(dateId);
        chronicle.WriteClicked += (sender, dateId) => WriteAt(dateId);
        chronicle.RemoveClicked += (sender, key) => editor?.Execute(new SetHistoryNoteCommand(key, RichText.Empty));
        Content = BuildLayout();
        ShowMode();
    }

    /// <summary>Raised when the author clicks "×" (the main window hides the panel).</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The text box (for tests).</summary>
    public HistoryEditorBox Box => box;

    /// <summary>The "All dates" view (for tests).</summary>
    public HistoryChronicleView Chronicle => chronicle;

    /// <summary>The key of the text in the box: a date's ID, or <see cref="HistoryNotes.BeforeFirstDate"/>.</summary>
    public string ShownKey => shownKey;

    /// <summary>True while "All dates" is shown instead of the text of one date.</summary>
    public bool ShowsAllDates
    {
        get => allDatesButton.IsChecked == true;
        set
        {
            thisDateButton.IsChecked = !value;
            allDatesButton.IsChecked = value;
        }
    }

    /// <summary>Follows another map's editor (a map was opened); typing for the old map is NOT handed to the new one.</summary>
    /// <param name="opened">The new map's editor.</param>
    public void Connect(MapEditor opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        if (editor != null)
        {
            editor.ShownDateChanged -= OnShownDateChanged;
            editor.NotesChanged -= OnNotesChanged;
            editor.AttributesChanged -= OnDatesMayHaveChanged;
            editor.UndoOrRedoStarting -= OnUndoOrRedoStarting;
            editor.ViewModeChanged -= OnViewModeChanged;
            editor.EditRefused -= OnEditRefused;
        }

        editor = opened;
        opened.ShownDateChanged += OnShownDateChanged;
        opened.NotesChanged += OnNotesChanged;
        opened.AttributesChanged += OnDatesMayHaveChanged;
        opened.UndoOrRedoStarting += OnUndoOrRedoStarting;
        opened.ViewModeChanged += OnViewModeChanged;
        opened.EditRefused += OnEditRefused;
        shownKey = HistoryNotes.KeyOf(opened.ShownDateId);
        box.Load(opened.Notes.Find(shownKey));
        ShowViewMode();
        Refresh();
    }

    /// <summary>
    /// Hands the typing to the map as one undo step, when the box's text
    /// differs from the map's (called when leaving the text, and by the main
    /// window before saving or dropping the map).
    /// </summary>
    public void SaveTypedText()
    {
        // Never in the middle of a map undo: a command recorded then would
        // clear the redo list (the typing was handed over just before it).
        if (editor == null || saving || editor.IsUndoingOrRedoing || box.Current.SameAs(editor.Notes.Find(shownKey)))
        {
            return;
        }

        saving = true;
        try
        {
            editor.Execute(new SetHistoryNoteCommand(shownKey, box.Current));
        }
        finally
        {
            saving = false;
        }
    }

    /// <summary>The words naming a date in the panel: its label, or <see cref="BeforeFirstDateName"/>.</summary>
    /// <param name="timeline">The map's dates.</param>
    /// <param name="key">A date's ID, or <see cref="HistoryNotes.BeforeFirstDate"/>.</param>
    /// <returns>The name, or null for a date that no longer exists.</returns>
    public static string? NameOf(Timeline timeline, string key)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        if (key == HistoryNotes.BeforeFirstDate)
        {
            return BeforeFirstDateName;
        }

        return timeline.Find(key)?.Label;
    }

    // Another date is shown: the typing goes to its own date, then the new date's text is shown.
    private void OnShownDateChanged(object? sender, EventArgs e)
    {
        if (editor == null)
        {
            return;
        }

        SaveTypedText();
        shownKey = HistoryNotes.KeyOf(editor.ShownDateId);
        box.Load(editor.Notes.Find(shownKey));
        Refresh();
    }

    // View mode (0.48.0): the text can be read and scrolled, not typed in.
    private void OnViewModeChanged(object? sender, EventArgs e)
    {
        ShowViewMode();
    }

    private void ShowViewMode()
    {
        bool on = editor != null && editor.ViewMode;
        box.Editor.IsReadOnly = on;
        // The style buttons are off in view mode and in the "All dates" view.
        foreach (Control button in new Control[] { boldButton, italicButton, underlineButton, bulletButton })
        {
            button.IsEnabled = !on && !ShowsAllDates;
        }
    }

    // A change refused in view mode (for example "Remove" in the All dates
    // view): show the map's text again in place of what was in the box.
    private void OnEditRefused(object? sender, EventArgs e)
    {
        if (editor != null && !box.Current.SameAs(editor.Notes.Find(shownKey)))
        {
            box.Load(editor.Notes.Find(shownKey));
        }
    }

    // The texts changed (a command, undo or redo on the map): shown again
    // unless the box already holds exactly that text (keeps the cursor).
    private void OnNotesChanged(object? sender, EventArgs e)
    {
        if (editor == null)
        {
            return;
        }

        RichText stored = editor.Notes.Find(shownKey);
        if (!saving && !box.Current.SameAs(stored))
        {
            box.Load(stored);
        }

        Refresh();
    }

    // A map undo or redo is about to start (Ctrl+Z on the map, the Edit menu or
    // another window): the typing goes in first, so the undo cannot throw it
    // away; Ctrl+Z then takes back this typing first, as the latest change.
    private void OnUndoOrRedoStarting(object? sender, EventArgs e)
    {
        SaveTypedText();
    }

    // Dates may have been added, renamed or deleted: their names are shown again.
    private void OnDatesMayHaveChanged(object? sender, EventArgs e)
    {
        Refresh();
    }

    // "Write" beside a date in "All dates": the map shows that date and the box its text.
    private void WriteAt(string? dateId)
    {
        editor?.ShowDate(dateId);
        ShowsAllDates = false;
        box.Editor.TextArea.Focus();
    }
}
