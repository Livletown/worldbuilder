// ConquestsWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Conquests" window (View menu, 0.107.0, the project owner's request):
// what each state gained and lost between two dates, shown on the map beside it.
//   - at the top, the two dates and the colours;
//   - the states with what they gained and lost; a click on one shows its
//     changes alone (ConquestsWindowStates.cs);
//   - then the kinds of change, and the fronts of the wars with their arrows
//     (ConquestsWindowChoices.cs);
//   - at the bottom, the changes in words, with the provinces' names
//     (ConquestsWindowDetails.cs).
// The comparison itself is made by ConquestView.cs (subset 1.27).
//
// WHY THE SECOND DATE IS THE DATE OF THE MAP: the names of states, the cities
// and the side panel follow the date of the map. With another date of its own,
// the window would colour one year and the rest of the app would show another.
// It also makes the usual keys for the next date move the front forward.
//
// WHY THE MAP CHANGES ONLY WHILE THE WINDOW IS OPEN: closing it is then always
// the way back to the ordinary map. Nothing here is saved in the map file.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Conquests window (see the file header).</summary>
public sealed partial class ConquestsWindow : Window
{
    private const string DatesHelp =
        "The map shows what changed from the first date to the second one. The second date is the date of the map: "
        + "changing it here or in the main window is the same thing, so going to the next date moves the comparison forward.";

    private readonly EditingSession session;
    private readonly Action<ConquestView?> show;
    private readonly ComboBox fromBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox toBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox statesBox = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock problemText = new TextBlock { TextWrapping = TextWrapping.Wrap, Classes = { "problem" } };

    // The IDs behind the lines of the boxes above, in the same order. Null: the start.
    private readonly List<string?> dateIds = new List<string?>();
    private readonly List<string> statesIds = new List<string>();
    private string statesId;
    private string? fromDateId;
    private bool movedFromStart;  // true when the opening itself took the map from the start to its last date
    private bool filling;  // true while the window itself fills its boxes: their change notices then mean nothing

    private ConquestsWindow(EditingSession session, string statesId, Action<ConquestView?> show)
    {
        this.session = session;
        this.statesId = statesId;
        this.show = show;
        Title = "Conquests";
        Width = 440;
        Height = 760;
        MinWidth = 380;
        MinHeight = 420;
        Content = MakeContent();
        fromBox.SelectionChanged += (sender, e) => PickFrom();
        toBox.SelectionChanged += (sender, e) => PickTo();
        statesBox.SelectionChanged += (sender, e) => PickStatesAttribute();
        stateList.SelectionChanged += (sender, e) => PickState();
        ConnectChoices();  // ConquestsWindowChoices.cs
    }

    /// <summary>What the map shows now, or null when it cannot be worked out (also read by tests).</summary>
    internal ConquestView? View { get; private set; }

    /// <summary>The list of the first date (for tests).</summary>
    internal ComboBox FromBox
    {
        get { return fromBox; }
    }

    /// <summary>The list of the second date (for tests).</summary>
    internal ComboBox ToBox
    {
        get { return toBox; }
    }

    /// <summary>The sentence that says why nothing is shown, or "" (for tests).</summary>
    internal string ProblemShown
    {
        get { return problemText.Text ?? ""; }
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="statesId">The States attribute compared first.</param>
    /// <param name="show">Shows a comparison on the map; null goes back to the ordinary map mode.</param>
    /// <param name="tryDateKey">Tries a key as "previous date" or "next date"; true when it was one.</param>
    /// <returns>The window, already shown.</returns>
    public static ConquestsWindow Open(Window main, EditingSession session, string statesId, Action<ConquestView?> show, Func<KeyEventArgs, bool> tryDateKey)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(statesId);
        ArgumentNullException.ThrowIfNull(show);
        ConquestsWindow? open = ToolWindows.FindOpen<ConquestsWindow>(main, window => window.session == session);
        if (open != null)
        {
            open.Activate();
            return open;
        }

        ConquestsWindow opened = new ConquestsWindow(session, statesId, show);
        opened.StartWithTwoDates();
        opened.Refresh();
        ToolWindows.FollowChanges(opened, session.Editor, opened.Refresh);
        UndoKeys.Listen(opened, session, message => { });
        opened.Closed += (sender, e) => opened.GiveBackTheMap();

        // Heard before the scroll area of the window (tunnelling): it would take the same keys to scroll.
        opened.AddHandler(KeyDownEvent, (sender, e) => e.Handled = e.Handled || tryDateKey(e), RoutingStrategies.Tunnel);
        PlaceAtTheRight(opened, main);
        _ = ToolWindows.ShowBeside(opened, main);  // nothing to read when it closes
        return opened;
    }

    // Over the side panel: in the middle it would hide the very map it colours. Never taller than the screen.
    private static void PlaceAtTheRight(ConquestsWindow opened, Window main)
    {
        const double FromTop = 90;
        Screen? screen = main.Screens.ScreenFromWindow(main);
        if (screen != null)
        {
            double under = ((screen.WorkingArea.Bottom - main.PointToScreen(new Point(0, FromTop)).Y) / screen.Scaling) - 50;  // 50: the title bar and a margin
            opened.Height = Math.Clamp(under, opened.MinHeight, opened.Height);
        }

        opened.WindowStartupLocation = WindowStartupLocation.Manual;
        opened.Position = main.PointToScreen(new Point(Math.Max(0, main.Bounds.Width - opened.Width - 24), FromTop));
    }

    // At the closing: the ordinary map mode, at the start when the opening alone had left it.
    private void GiveBackTheMap()
    {
        if (movedFromStart)
        {
            session.Editor.ShowDate(null);
        }

        show(null);
    }

    // At the opening: the date of the map and the one before it. At the start of the history there
    // is nothing before, so the map goes to its last date and the whole history is compared.
    private void StartWithTwoDates()
    {
        IReadOnlyList<HistoryDate> dates = session.Editor.Timed.Timeline.Dates;
        if (session.Editor.ShownDateId == null && dates.Count > 0)
        {
            session.Editor.ShowDate(dates[dates.Count - 1].Id);
            movedFromStart = true;
            session.Editor.ShownDateChanged += (sender, e) => movedFromStart = false;  // the user went to another date since
            fromDateId = null;
            return;
        }

        for (int i = 1; i < dates.Count; i++)
        {
            if (dates[i].Id == session.Editor.ShownDateId)
            {
                fromDateId = dates[i - 1].Id;
            }
        }
    }

    // Reads the map again and shows the comparison, here and on the map.
    private void Refresh()
    {
        filling = true;
        FillDates();
        FillStatesAttributes();
        FillWarKinds();  // ConquestsWindowChoices.cs
        View = statesIds.Count == 0 ? null : MakeView();
        FillStateList();
        FillKinds();  // ConquestsWindowChoices.cs
        problemText.Text = ProblemNow();
        problemText.IsVisible = problemText.Text.Length > 0;
        ShowDetails();  // ConquestsWindowDetails.cs
        filling = false;
        show(View);
    }

    private ConquestView MakeView()
    {
        MapEditor editor = session.Editor;
        ConquestView view = ConquestView.Of(editor.Map, editor.Timed, editor.Characters, editor.ShownDateId, ChoicesNow());
        if (focusStateId == null || view.After.States.FindState(focusStateId) != null)
        {
            return view;
        }

        focusStateId = null;  // the state looked at was deleted
        return ConquestView.Of(editor.Map, editor.Timed, editor.Characters, editor.ShownDateId, ChoicesNow());
    }

    private string ProblemNow()
    {
        if (View == null)
        {
            return "This map has no states yet: World > States... makes them.";
        }

        if (View.Timeline.Dates.Count == 0)
        {
            return "This map has no dates yet: Map > New date... makes one.";
        }

        if (!View.IsForward)
        {
            return "The second date must come after the first one.";
        }

        return View.Changes.Count == 0 ? "No province changed hands between these two dates." : "";
    }

    private void FillDates()
    {
        Timeline timeline = session.Editor.Timed.Timeline;
        dateIds.Clear();
        dateIds.Add(null);
        List<string> names = new List<string> { DateDraft.StartingName };
        foreach (HistoryDate date in timeline.Dates)
        {
            dateIds.Add(date.Id);
            names.Add(DateDraft.Describe(date));
        }

        fromDateId = timeline.Find(fromDateId)?.Id;  // a deleted date: from the start
        FillBox(fromBox, names, dateIds.IndexOf(fromDateId));
        FillBox(toBox, names, dateIds.IndexOf(session.Editor.ShownDateId));
    }

    // The lines of a box are given only when they changed: the box may be telling of a click on one of them.
    private static void FillBox(ComboBox box, List<string> names, int selected)
    {
        if (box.ItemsSource is not List<string> before || !before.SequenceEqual(names))
        {
            box.ItemsSource = names;
        }

        box.SelectedIndex = selected;
    }

    private void FillStatesAttributes()
    {
        statesIds.Clear();
        List<string> names = new List<string>();
        foreach (AttributeDefinition attribute in session.Editor.Attributes.Attributes)
        {
            if (attribute.Kind == AttributeKind.States && (!attribute.Hidden || session.ShowHidden || attribute.Id == statesId))
            {
                statesIds.Add(attribute.Id);
                names.Add(attribute.Name.Length > 0 ? attribute.Name : "(no name)");
            }
        }

        if (statesIds.Count > 0 && !statesIds.Contains(statesId))
        {
            statesId = statesIds[0];  // the one compared was deleted
            focusStateId = null;
        }

        FillBox(statesBox, names, statesIds.IndexOf(statesId));
        statesBox.IsVisible = statesIds.Count > 1;
        statesLabel.IsVisible = statesBox.IsVisible;
    }

    private void PickFrom()
    {
        if (!filling && fromBox.SelectedIndex >= 0)
        {
            fromDateId = dateIds[fromBox.SelectedIndex];
            Refresh();
        }
    }

    private void PickTo()
    {
        if (!filling && toBox.SelectedIndex >= 0)
        {
            session.Editor.ShowDate(dateIds[toBox.SelectedIndex]);  // comes back through FollowChanges
        }
    }

    private void PickStatesAttribute()
    {
        if (!filling && statesBox.SelectedIndex >= 0)
        {
            statesId = statesIds[statesBox.SelectedIndex];
            focusStateId = null;
            Refresh();
        }
    }
}
