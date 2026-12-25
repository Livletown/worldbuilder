// MainWindowDates.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the history
// dates (step 9), in the row of the map mode list:
//   - the "Date" list: "Starting values (before any date)", then every date
//     in order; picking one shows the map at that date;
//   - "Previous" and "Next" (keys Page Up and Page Down) step through the dates;
//   - "New date...", "Change date..." and "Delete date" change the dates
//     themselves (DateDialog.cs); each is one undo step;
//   - "All dates..." opens the Dates window (DatesWindow.cs, 0.59.0), to
//     search, group, copy or delete several;
//   - a hint says where values set now go: "from Year 1066 on", or into the
//     starting values.
//
// WHY: the project owner's choice for step 9 (decision card, 5 December
// 2026): a date list with previous/next buttons and keys, beside the map
// mode list. Showing a date is not a change of the map (MapEditorTime.cs):
// the editor works out the values at the date, and everything that shows
// attributes (map modes, legend, panel) follows its AttributesChanged notice.

using System;
using System.Collections.Generic;
using Avalonia.Input;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The date list and the date buttons of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private bool fillingDates;
    private bool datesConnected;

    // The editor whose dates the list follows (the open map's).
    private MapEditor? datesEditor;

    /// <summary>The names in the date list, in order (for tests).</summary>
    public IReadOnlyList<string> DateNames { get; private set; } = new List<string>();

    /// <summary>Shows the date just before the one shown (from the first date: the starting values).</summary>
    public void ShowPreviousDate()
    {
        if (session == null || session.Editor.ShownDateId == null)
        {
            return;
        }

        HistoryDate? previous = session.Editor.Timed.Timeline.Previous(session.Editor.ShownDateId);
        session.Editor.ShowDate(previous?.Id);
    }

    /// <summary>Shows the date just after the one shown (from the starting values: the first date).</summary>
    public void ShowNextDate()
    {
        if (session == null)
        {
            return;
        }

        Timeline timeline = session.Editor.Timed.Timeline;
        HistoryDate? next = session.Editor.ShownDateId == null
            ? (timeline.Dates.Count > 0 ? timeline.Dates[0] : null)
            : timeline.Next(session.Editor.ShownDateId);
        if (next != null)
        {
            session.Editor.ShowDate(next.Id);
        }
    }

    /// <summary>Adds a date (one undo step) and shows the map at it.</summary>
    /// <param name="label">The date's label.</param>
    /// <param name="order">The date's number (not used by another date).</param>
    /// <returns>What happened (a refusal says why, for example a number already used).</returns>
    public CommandResult AddDate(string label, double order)
    {
        if (session == null)
        {
            return CommandResult.Refused("Add date", "No map is open.");
        }

        HistoryDate date = new HistoryDate(StableIds.NewDateId(), label, order);
        CommandResult result = session.Editor.Execute(new AddDateCommand(date));
        if (result.WasDone)
        {
            session.Editor.ShowDate(date.Id);
        }

        return result;
    }

    // Called when a map is opened: the list follows the new map's editor.
    private void ConnectDates(MapEditor editor)
    {
        if (!datesConnected)
        {
            datesConnected = true;
            DateBox.SelectionChanged += (sender, e) => OnDatePicked();
            PreviousDateButton.Click += (sender, e) => ShowPreviousDate();
            NextDateButton.Click += (sender, e) => ShowNextDate();
            NewDateButton.Click += async (sender, e) => await AskNewDate();
            ChangeDateButton.Click += async (sender, e) => await AskChangeDate();
            DeleteDateButton.Click += async (sender, e) => await AskDeleteDate();
            AllDatesButton.Click += async (sender, e) => await ShowAllDates();
            AllDatesMenuItem.Click += async (sender, e) => await ShowAllDates();
            NewDateMenuItem.Click += async (sender, e) => await AskNewDate();
            ChangeDateMenuItem.Click += async (sender, e) => await AskChangeDate();
            DeleteDateMenuItem.Click += async (sender, e) => await AskDeleteDate();
        }

        if (datesEditor != null)
        {
            datesEditor.AttributesChanged -= OnDatesMayHaveChanged;
        }

        datesEditor = editor;
        editor.AttributesChanged += OnDatesMayHaveChanged;
        FillDates();
    }

    // Every change of the dates, and every other date shown, comes with an
    // AttributesChanged notice: the list is simply made again.
    private void OnDatesMayHaveChanged(object? sender, EventArgs e)
    {
        FillDates();
    }

    private void FillDates()
    {
        List<string> names = new List<string> { DateDraft.StartingName };
        int shown = 0;
        HistoryDate? shownDate = null;
        if (session != null)
        {
            Timeline timeline = session.Editor.Timed.Timeline;
            foreach (HistoryDate date in timeline.Dates)
            {
                names.Add(DateDraft.Describe(date));
            }

            shown = timeline.IndexOf(session.Editor.ShownDateId) + 1;
            shownDate = timeline.Find(session.Editor.ShownDateId);
        }

        DateNames = names;
        fillingDates = true;
        DateBox.ItemsSource = names;
        DateBox.SelectedIndex = shown;
        fillingDates = false;
        ChangeDateButton.IsEnabled = shownDate != null;
        DeleteDateButton.IsEnabled = shownDate != null;
        ChangeDateMenuItem.IsEnabled = shownDate != null;
        DeleteDateMenuItem.IsEnabled = shownDate != null;
        PreviousDateButton.IsEnabled = shownDate != null;
        NextDateButton.IsEnabled = shown < names.Count - 1;
        DateHint.Text = shownDate == null
            ? "Values set now are starting values."
            : "Values set now hold from " + shownDate.Label + " on.";
        LockForViewMode();  // greys the date buttons again in view mode (MainWindowViewMode.cs)
    }

    // A date picked in the list (not while the list is being filled).
    private void OnDatePicked()
    {
        if (fillingDates || session == null || DateBox.SelectedIndex < 0)
        {
            return;
        }

        int position = DateBox.SelectedIndex - 1;
        IReadOnlyList<HistoryDate> dates = session.Editor.Timed.Timeline.Dates;
        session.Editor.ShowDate(position >= 0 && position < dates.Count ? dates[position].Id : null);
    }

    // Page Up / Page Down: previous / next date (called by OnKeyDown,
    // MainWindowToolbar.cs). Not while typing in a box, nor with other keys held.
    private bool TryDateKey(KeyEventArgs e)
    {
        if (IsWritingIn(e.Source) || e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (e.Key == Key.PageUp)
        {
            ShowPreviousDate();
            return true;
        }

        if (e.Key == Key.PageDown)
        {
            ShowNextDate();
            return true;
        }

        return false;
    }

    // "All dates...": the Dates window (DatesWindow.cs), beside the map.
    private async System.Threading.Tasks.Task ShowAllDates()
    {
        if (session != null)
        {
            await DatesWindow.ShowAsync(this, session, message => StatusText.Text = message);
        }
    }

    private async System.Threading.Tasks.Task AskNewDate()
    {
        if (session == null)
        {
            return;
        }

        DateDialogResult? typed = await DateDialog.AskAsync(this, null, DateDraft.NextNumber(session.Editor.Timed.Timeline));
        if (typed != null)
        {
            CommandResult result = AddDate(typed.Label, typed.Order);
            MessageText.Text = result.WasDone ? "Date added: " + typed.Label + "." : result.RefusalReason;
        }
    }

    private async System.Threading.Tasks.Task AskChangeDate()
    {
        HistoryDate? date = session?.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        if (date == null)
        {
            return;
        }

        DateDialogResult? typed = await DateDialog.AskAsync(this, date, date.Order);
        if (typed != null && session != null)
        {
            CommandResult result = session.Editor.Execute(new ChangeDateCommand(date.With(typed.Label, typed.Order)));
            MessageText.Text = result.WasDone ? "Date changed." : result.RefusalReason;
        }
    }

    private async System.Threading.Tasks.Task AskDeleteDate()
    {
        HistoryDate? date = session?.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        if (date == null || session == null)
        {
            return;
        }

        int changes = session.Editor.Timed.Log.CountAt(date.Id);
        if (changes > 0)
        {
            string question = "Delete the date '" + date.Label + "' and the " + changes
                + " value change(s) made at it, on provinces and cities? (Undo brings them back.)";
            if (await ChoiceDialog.AskAsync(this, "Delete date", question, "Delete", "Cancel") != 0)
            {
                return;
            }
        }

        CommandResult result = session.Editor.Execute(new DeleteDateCommand(date.Id));
        MessageText.Text = result.WasDone ? "Date deleted: " + date.Label + "." : result.RefusalReason;
    }
}
