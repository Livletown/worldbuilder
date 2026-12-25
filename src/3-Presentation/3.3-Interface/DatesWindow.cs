// DatesWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Dates" window (0.59.0), opened by "All dates..." beside the
// date list of the main window, or Map > All history dates...: every date
// of the history in the common list (DateList.cs), to search, group, put in
// folders, copy and delete several at once. Under it:
//   - "Show on the map": shows the map at the date selected (a double-click
//     or Enter does the same);
//   - "Starting values": shows the map before any date;
//   - "New date..." and "Change...": the same questions as in the main window.
//
// WHY BESIDE THE DROP-DOWN LIST, not in its place: the drop-down list and
// Page Up / Page Down stay the quick way to step through a few dates; a
// drop-down list closes at the first click, so several dates could not be
// selected or dragged in it.
//
// WHY A CLICK ONLY SELECTS: working out a big map at another date takes a
// moment, and selecting ten dates to delete must not show ten maps.
//
// IT DOES NOT BLOCK THE MAIN WINDOW and follows every change (ToolWindows.cs).

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Dates window (see the file header).</summary>
public sealed class DatesWindow : Window
{
    private readonly EditingSession session;
    private readonly Action<string> status;
    private readonly ObjectBrowser browser;
    private readonly Button show = new Button { Content = "Show on the map" };
    private readonly Button change = new Button { Content = "Change..." };
    private readonly TextBlock message = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = 0.8, Margin = new Thickness(0, 6, 0, 0) };

    private DatesWindow(EditingSession session, Action<string> status)
    {
        this.session = session;
        this.status = status;
        Title = "Dates";
        Width = 560;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = DateList.Make(session, Tell);
        browser.SelectionChanged += (sender, e) => ShowWhatApplies();
        browser.Picked += (sender, row) => ShowDate(row.Id);
        Content = MakeLayout();
        Opened += (sender, e) => browser.FocusSearch();
        KeyDown += OnUndoKeys;
        ToolWindows.FollowChanges(this, session.Editor, () => browser.Reload());
        browser.Reload(session.Editor.ShownDateId);
        ShowWhatApplies();
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed (at once when it was already open).</returns>
    public static async Task ShowAsync(Window owner, EditingSession session, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        Window main = ToolWindows.MainOf(owner);
        DatesWindow? open = ToolWindows.FindOpen<DatesWindow>(main, window => window.session == session);
        if (open != null)
        {
            open.Activate();
            return;
        }

        await ToolWindows.ShowBeside(new DatesWindow(session, status), main);
    }

    private DockPanel MakeLayout()
    {
        show.Click += (sender, e) => ShowDate(browser.SelectedIds[0]);
        change.Click += async (sender, e) => await AskChange();
        Button start = new Button { Content = "Starting values" };
        ToolTip.SetTip(start, "Shows the map as it is before any date.");
        start.Click += (sender, e) => ShowDate(null);
        Button newDate = new Button { Content = "New date..." };
        newDate.Click += async (sender, e) => await AskNew();
        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();

        WrapPanel buttons = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
        foreach (Button button in new[] { show, start, newDate, change, close })
        {
            button.Margin = new Thickness(0, 0, 8, 0);
            buttons.Children.Add(button);
        }

        DockPanel layout = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        DockPanel.SetDock(message, Dock.Bottom);
        layout.Children.Add(buttons);
        layout.Children.Add(message);
        layout.Children.Add(browser);
        return layout;
    }

    private void ShowWhatApplies()
    {
        bool one = browser.SelectedIds.Count == 1;
        show.IsEnabled = one;
        change.IsEnabled = one;
    }

    // Here and in the main window's status line.
    private void Tell(string text)
    {
        message.Text = text;
        status(text);
    }

    private void ShowDate(string? dateId)
    {
        if (dateId == null || session.Editor.Timed.Timeline.Find(dateId) != null)
        {
            session.Editor.ShowDate(dateId);
        }
    }

    private async Task AskNew()
    {
        DateDialogResult? typed = await DateDialog.AskAsync(this, null, DateDraft.NextNumber(session.Editor.Timed.Timeline));
        if (typed == null)
        {
            return;
        }

        HistoryDate date = new HistoryDate(StableIds.NewDateId(), typed.Label, typed.Order);
        CommandResult result = session.Editor.Execute(new AddDateCommand(date));
        Report(result);
        if (result.WasDone)
        {
            browser.Reload(date.Id);
        }
    }

    private async Task AskChange()
    {
        IReadOnlyList<string> ids = browser.SelectedIds;
        HistoryDate? date = ids.Count == 1 ? session.Editor.Timed.Timeline.Find(ids[0]) : null;
        if (date == null)
        {
            return;
        }

        DateDialogResult? typed = await DateDialog.AskAsync(this, date, date.Order);
        if (typed != null)
        {
            Report(session.Editor.Execute(new ChangeDateCommand(date.With(typed.Label, typed.Order))));
        }
    }

    private void Report(CommandResult result)
    {
        Tell(result.CommandName + ": " + (result.WasDone ? "done (Ctrl+Z to undo)." : result.RefusalReason));
    }

    // Ctrl+Z undoes and Ctrl+Y (or Ctrl+Shift+Z) redoes the last step of the map, as in the other windows.
    private void OnUndoKeys(object? sender, KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!command || (e.Key != Key.Z && e.Key != Key.Y))
        {
            return;
        }

        e.Handled = true;
        bool redo = e.Key == Key.Y || (e.KeyModifiers & KeyModifiers.Shift) != 0;
        string? name = redo ? session.Editor.Redo() : session.Editor.Undo();
        Tell(name == null ? (redo ? "Nothing to redo." : "Nothing to undo.") : (redo ? "Redone: " : "Undone: ") + name);
    }
}
