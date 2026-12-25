// TimelinePanel.cs (subset 3.3 Interface)
//
// WHAT: the TIMELINE PANEL (0.47.0, the project owner's request of
// 9 December 2026, with a picture of a school history frieze): a second
// panel under the map, hidden until View > "Show the timeline" (F5) or
// the "Timeline" button opens it:
//   ┌──────────────────────────────────────────────────────────────────┐
//   │ Timeline [+ Period] [+ Event at a date] [+ Event from… to…]       │
//   │          Rulers row: [King of France ▾]  [Fit]                  × │
//   ├──────────────────────────────────────────────────────────────────┤
//   │ (the painted timeline, TimelineCanvas.cs)                         │
//   └──────────────────────────────────────────────────────────────────┘
// The owner's choices (10 December 2026): periods he makes himself, with
// sub-periods in rows under the main band, plus an optional row made from
// a state's rulers; events "at d/m/y (or m/y or y)" and events "from X to
// Y" as two different things; forms to type them AND dragging to move them.
//
// This file connects the panel to the map; the forms are in
// TimelinePanelForms.cs, the other part of this class.
//
// WHY THE TIMELINE HAS ITS OWN DATES: a period or an event often falls
// between the map's history dates (a battle in May 1804 when the map has
// a date for 1800 and one for 1810). The map's dates are marked on the
// axis; a click on the axis shows the map at the nearest one.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The timeline panel under the map (see the file header).</summary>
public sealed partial class TimelinePanel : UserControl
{
    private readonly TimelineCanvas canvas = new TimelineCanvas();
    private readonly ComboBox rulersBox = new ComboBox { Width = 200, Focusable = false };
    private readonly List<string?> rulersStateIds = new List<string?>();  // one per line of rulersBox
    private readonly Button closeButton = new Button { Content = "×", Focusable = false, Padding = new Avalonia.Thickness(8, 2) };

    private MapEditor? editor;
    private bool fillingRulers;     // true while the rulers list is refilled (its changes are not the author's)
    private bool fitPending = true; // fit the years to the content once the panel has a width

    /// <summary>Creates the panel, with no map.</summary>
    public TimelinePanel()
    {
        rulersBox.SelectionChanged += (sender, e) => OnRulersChosen();
        closeButton.Click += (sender, e) => CloseRequested?.Invoke(this, EventArgs.Empty);
        ToolTip.SetTip(closeButton, "Hide the timeline (View > Show the timeline, F5)");
        ToolTip.SetTip(rulersBox, "A row under the periods with the reigns of a state's rulers (the holders of its head-of-state function, in the States window)");
        canvas.AxisClicked += (sender, position) => ShowNearestMapDate(position);
        canvas.PeriodMoved += (sender, moved) => editor?.Execute(new PutPeriodCommand(moved.Period, moved.Name));
        canvas.EventMoved += (sender, item) => editor?.Execute(new PutEventCommand(item, "Move event"));
        canvas.DeleteRequested += (sender, id) => editor?.Execute(new RemoveFromTimelineCommand(id));
        canvas.ItemOpened += async (sender, id) => await OpenAsync(id);
        canvas.EmptyDoubleClicked += async (sender, date) => await AddAsync(TimelineFormKind.EventAt, date);
        canvas.SizeChanged += (sender, e) => FitIfPending();
        Content = BuildLayout();
    }

    /// <summary>Raised when the author clicks "×" (the main window hides the panel).</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The painted timeline (for tests).</summary>
    public TimelineCanvas Canvas => canvas;

    /// <summary>The "Rulers row" list (for tests).</summary>
    public ComboBox RulersBox => rulersBox;

    /// <summary>Follows another map's editor (a map was opened).</summary>
    /// <param name="opened">The new map's editor.</param>
    public void Connect(MapEditor opened)
    {
        ArgumentNullException.ThrowIfNull(opened);
        if (editor != null)
        {
            editor.TimelineChanged -= OnMapChanged;
            editor.CharactersChanged -= OnMapChanged;
            editor.AttributesChanged -= OnMapChanged;
            editor.ShownDateChanged -= OnMapChanged;
            editor.EditRefused -= OnMapChanged;
        }

        editor = opened;
        opened.TimelineChanged += OnMapChanged;
        opened.CharactersChanged += OnMapChanged;
        opened.AttributesChanged += OnMapChanged;
        opened.ShownDateChanged += OnMapChanged;
        opened.EditRefused += OnMapChanged;  // view mode (0.48.0): a drag refused goes back to its place
        canvas.Select(null);
        Refresh();
        fitPending = true;
        FitIfPending();
    }

    /// <summary>Shows the years of every period, event and map date (the "Fit" button).</summary>
    public void FitAll()
    {
        canvas.FitAll();
    }

    /// <summary>The map dates as the axis marks them (their number is their place).</summary>
    /// <param name="timeline">The map's dates.</param>
    /// <returns>One mark per date.</returns>
    public static List<TimelineMapDate> MapDatesOf(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        List<TimelineMapDate> dates = new List<TimelineMapDate>();
        foreach (HistoryDate date in timeline.Dates)
        {
            dates.Add(new TimelineMapDate(date.Id, date.Label, date.Order));
        }

        return dates;
    }

    /// <summary>
    /// Delete pressed while the keyboard is on the "i" of the bar, not on the
    /// timeline: it still means the selected event, never the provinces of the map.
    /// </summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnKeyDown(e);
        if (!e.Handled && (e.Key == Key.Delete || e.Key == Key.Back))
        {
            canvas.RequestDelete();
            e.Handled = true;
        }
    }

    private Control BuildLayout()
    {
        WrapPanel bar = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Avalonia.Thickness(6, 4) };
        bar.Children.Add(new TextBlock { Text = "Timeline", FontWeight = FontWeight.SemiBold, FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(0, 0, 10, 0) });
        bar.Children.Add(BarButton("+ Period", "A coloured band from a date to a date; sub-periods go in rows under the main band", async () => await AddAsync(TimelineFormKind.Period, null)));
        bar.Children.Add(BarButton("+ Event at a date", "An event on one day, month or year (double-click an empty place of the timeline does the same)", async () => await AddAsync(TimelineFormKind.EventAt, null)));
        bar.Children.Add(BarButton("+ Event from… to…", "An event that lasts, from a date to a date", async () => await AddAsync(TimelineFormKind.EventSpan, null)));
        bar.Children.Add(new TextBlock { Text = "Rulers row:", VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(12, 0, 4, 0) });
        bar.Children.Add(rulersBox);
        bar.Children.Add(BarButton("Fit", "Show every period, event and map date", FitAll));
        bar.Children.Add(new InfoButton("Wheel: zoom.\nDrag: move.\nDouble-click: change; on an empty place, a new event.\nDelete: remove.") { Margin = new Avalonia.Thickness(12, 0, 0, 0) });

        DockPanel top = new DockPanel();
        DockPanel.SetDock(closeButton, Dock.Right);
        top.Children.Add(closeButton);
        top.Children.Add(bar);

        ScrollViewer scroller = new ScrollViewer
        {
            Content = canvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };
        DockPanel whole = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        whole.Children.Add(top);
        whole.Children.Add(scroller);
        return new Border { Child = whole, BorderBrush = Brushes.Gray, BorderThickness = new Avalonia.Thickness(0, 1, 0, 0) };
    }

    private static Button BarButton(string text, string tip, Action click)
    {
        Button button = new Button { Content = text, Focusable = false, Margin = new Avalonia.Thickness(0, 0, 4, 0) };
        ToolTip.SetTip(button, tip);
        button.Click += (sender, e) => click();
        return button;
    }

    private void OnMapChanged(object? sender, EventArgs e)
    {
        Refresh();
    }

    // Shows the map's timeline, reigns and dates again, and the rulers list.
    private void Refresh()
    {
        if (editor == null)
        {
            return;
        }

        TimelineBook book = editor.TimelineBook;
        IReadOnlyList<Reign> reigns = book.RulersStateId == null ? new List<Reign>() : Reigns.Of(editor.Characters, book.RulersStateId);
        canvas.Show(book, reigns, book.RulersStateId != null, MapDatesOf(editor.Timed.Timeline), editor.ShownDateId);
        FillRulers(book.RulersStateId);
    }

    // "(none)" and every state that has a head-of-state function, named by that function ("King of France").
    private void FillRulers(string? chosen)
    {
        fillingRulers = true;
        try
        {
            rulersBox.Items.Clear();
            rulersStateIds.Clear();
            rulersBox.Items.Add("(none)");
            rulersStateIds.Add(null);
            foreach (StateFunction function in editor!.Characters.Functions)
            {
                if (function.IsHeadOfState && !rulersStateIds.Contains(function.StateId))
                {
                    rulersBox.Items.Add(function.ShownName);
                    rulersStateIds.Add(function.StateId);
                }
            }

            if (chosen != null && !rulersStateIds.Contains(chosen))
            {
                rulersBox.Items.Add("(a state with no ruler)");  // kept as it is in the file
                rulersStateIds.Add(chosen);
            }

            rulersBox.SelectedIndex = rulersStateIds.IndexOf(chosen);
        }
        finally
        {
            fillingRulers = false;
        }
    }

    private void OnRulersChosen()
    {
        int index = rulersBox.SelectedIndex;
        if (fillingRulers || editor == null || index < 0 || index >= rulersStateIds.Count)
        {
            return;
        }

        // Sent once the list has finished its own change: the command refills the list, which a
        // list cannot do in the middle of telling its choice.
        string? stateId = rulersStateIds[index];
        MapEditor shown = editor;
        Dispatcher.UIThread.Post(() => shown.Execute(new SetRulersRowCommand(stateId)));
    }

    // A click on the axis: the map shows the date whose number is nearest to the place clicked.
    private void ShowNearestMapDate(double position)
    {
        if (editor == null)
        {
            return;
        }

        HistoryDate? nearest = null;
        foreach (HistoryDate date in editor.Timed.Timeline.Dates)
        {
            if (nearest == null || Math.Abs(date.Order - position) < Math.Abs(nearest.Order - position))
            {
                nearest = date;
            }
        }

        if (nearest != null)
        {
            editor.ShowDate(nearest.Id);
        }
    }

    private void FitIfPending()
    {
        if (fitPending && canvas.Bounds.Width > 0)
        {
            fitPending = false;
            canvas.FitAll();
        }
    }
}
