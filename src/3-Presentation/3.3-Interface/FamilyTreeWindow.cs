// FamilyTreeWindow.cs (subset 3.3 Interface)
//
// WHAT: the family tree window (format 1.13, the project owner's choice
// D2, CK3-like): the tree around one person, ancestors above, descendants
// below, spouses to the right, brothers and sisters to the left. A click
// on anyone draws the tree again around them; "Back" returns to the
// person before. The boxes and lines are placed by FamilyTreeLayout
// (subset 1.9) and drawn by FamilyTreeDrawing.cs.
// At the top: how many generations above and below, "Back", "Go to..."
// (choose anyone in the map) and the date the ages are given at.
// Ctrl+Z and Ctrl+Y work here too; the tree follows any change.
// The same window also shows the HOUSE VIEW (format 1.14, spec 4): boxes
// are lineages instead of people; "Houses" and "People" switch between the
// two (FamilyTreeWindowHouses.cs).
//
// WHY ITS OWN WINDOW (the project owner's choice D1): a tree needs room;
// it can be moved to a second screen while the map stays visible. It does
// not block the main window (ToolWindows.cs); there is one at a time:
// asking for another tree draws the open one around the person asked for.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow : Window
{
    // The generations drawn when the window opens (inferred: the CK3-like
    // view shows grandparents to grandchildren and a little more).
    private const int StartGenerations = 3;

    private readonly EditingSession session;
    private readonly Stack<string> visited = new Stack<string>();
    private readonly NumericUpDown upBox = MakeGenerationBox();
    private readonly NumericUpDown downBox = MakeGenerationBox();
    private readonly Button backButton = new Button { Content = "Back", IsEnabled = false };
    private readonly StackPanel generationsPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly TextBlock dateText = new TextBlock { Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center };
    private readonly ScrollViewer scroller = new ScrollViewer
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
    };

    private FamilyTreeWindow(EditingSession session, string? focusId, string? houseFocusId)
    {
        this.session = session;
        FocusId = focusId ?? "";
        HouseFocusId = houseFocusId;
        ShowingHouses = focusId == null;
        Width = 1100;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        upBox.ValueChanged += (sender, e) => Redraw();
        downBox.ValueChanged += (sender, e) => Redraw();
        backButton.Click += (sender, e) => GoBack();
        Button goTo = new Button { Content = "Go to..." };
        goTo.Click += async (sender, e) => await GoTo();
        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();

        StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 8) };
        bar.Children.Add(modeButton);  // FamilyTreeWindowHouses.cs
        generationsPanel.Children.Add(new TextBlock { Text = "Generations above", VerticalAlignment = VerticalAlignment.Center });
        generationsPanel.Children.Add(upBox);
        generationsPanel.Children.Add(new TextBlock { Text = "below", VerticalAlignment = VerticalAlignment.Center });
        generationsPanel.Children.Add(downBox);
        bar.Children.Add(generationsPanel);
        bar.Children.Add(backButton);
        bar.Children.Add(goTo);
        bar.Children.Add(close);
        bar.Children.Add(dateText);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bar, Dock.Top);
        content.Children.Add(bar);
        content.Children.Add(scroller);
        Content = content;
        KeyDown += OnUndoKeys;
        session.Editor.CharactersChanged += OnCharactersChanged;
        Closed += (sender, e) => session.Editor.CharactersChanged -= OnCharactersChanged;
        modeButton.Click += (sender, e) => SwitchMode();
        Redraw();
    }

    /// <summary>The person the tree is drawn around.</summary>
    public string FocusId { get; private set; }

    /// <summary>The tree drawn now (for the tests).</summary>
    public FamilyTree Tree { get; private set; } = new FamilyTree(new List<TreeBox>(), new List<TreeLine>(), false);

    /// <summary>
    /// Opens the window without blocking the main window (ToolWindows.cs), or
    /// brings the open one to the front, drawn around the person asked for.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="focusId">The person shown first.</param>
    /// <returns>
    /// A task that ends when the window is closed; its result is the person
    /// the tree was last drawn around. When the window was already open, the
    /// task ends at once with null.
    /// </returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, string focusId)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrEmpty(focusId);
        Window main = ToolWindows.MainOf(owner);
        FamilyTreeWindow? open = FindOpen(main, session);
        if (open != null)
        {
            open.ShowPerson(focusId);
            open.Activate();
            return null;
        }

        FamilyTreeWindow window = new FamilyTreeWindow(session, focusId, null);
        window.FollowDateShown();  // FamilyTreeWindowOpen.cs
        await ToolWindows.ShowBeside(window, main);
        return session.Editor.Characters.Find(window.FocusId) == null ? null : window.FocusId;
    }

    /// <summary>Draws the tree around another person ("Back" returns to the one before).</summary>
    /// <param name="characterId">The person.</param>
    public void CentreOn(string characterId)
    {
        if (characterId == FocusId || session.Editor.Characters.Find(characterId) == null)
        {
            return;
        }

        visited.Push(FocusId);
        FocusId = characterId;
        Redraw();
    }

    // "Back": the person (or lineage) shown before.
    private void GoBack()
    {
        Stack<string> stack = ShowingHouses ? visitedHouses : visited;
        if (stack.Count == 0)
        {
            return;
        }

        if (ShowingHouses)
        {
            HouseFocusId = stack.Pop();
        }
        else
        {
            FocusId = stack.Pop();
        }

        Redraw();
    }

    // "Go to...": choose anyone (or any lineage) in the map.
    private async Task GoTo()
    {
        if (ShowingHouses)
        {
            List<CharacterRow> lineages = LineageListing.RowsOf(session.Editor.Characters);
            string? lineage = await CharacterChooserWindow.ChooseAsync(this, "Show the house view of...", lineages, "lineage");
            if (lineage != null)
            {
                CentreOnHouse(lineage);
            }

            return;
        }

        List<CharacterRow> rows = CharacterListing.RowsOf(session.Editor.Characters, CharactersWindow.ShownNumber(session.Editor));
        string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Show the family tree of...", rows);
        if (chosen != null)
        {
            CentreOn(chosen);
        }
    }

    private static NumericUpDown MakeGenerationBox()
    {
        return new NumericUpDown
        {
            Minimum = 0,
            Maximum = FamilyTreeLayout.MaxGenerations,
            Value = StartGenerations,
            Increment = 1,
            FormatString = "0",
            Width = 110,
        };
    }

    // Ctrl+Z / Ctrl+Y (Cmd on a Mac): the keys of the main window work only
    // there, so it answers the undo keys itself; the tree follows (OnCharactersChanged).
    private void OnUndoKeys(object? sender, Avalonia.Input.KeyEventArgs e)
    {
        bool command = (e.KeyModifiers & (Avalonia.Input.KeyModifiers.Control | Avalonia.Input.KeyModifiers.Meta)) != 0;
        if (command && e.Key == Avalonia.Input.Key.Z && (e.KeyModifiers & Avalonia.Input.KeyModifiers.Shift) == 0)
        {
            e.Handled = true;
            session.Editor.Undo();
        }
        else if (command && (e.Key == Avalonia.Input.Key.Y || e.Key == Avalonia.Input.Key.Z))
        {
            e.Handled = true;
            session.Editor.Redo();
        }
    }

    // An edit elsewhere (undo in the main window, for example): draw again,
    // after the change has been fully told.
    private void OnCharactersChanged(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(Redraw);
    }

    private void Redraw()
    {
        modeButton.Content = ShowingHouses ? "People" : "Houses";
        generationsPanel.IsVisible = !ShowingHouses;
        if (ShowingHouses)
        {
            RedrawHouses();  // FamilyTreeWindowHouses.cs
            return;
        }

        CharacterBook book = session.Editor.Characters;
        Character? focus = book.Find(FocusId);
        Title = "Family tree" + (focus == null ? "" : ": " + focus.ShownName);
        backButton.IsEnabled = visited.Count > 0;
        HistoryDate? shown = session.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        dateText.Text = shown == null ? "Show a history date in the main window to see ages." : "Ages in " + shown.Label + ".";
        int up = (int)(upBox.Value ?? StartGenerations);
        int down = (int)(downBox.Value ?? StartGenerations);
        Tree = FamilyTreeLayout.Build(book, FocusId, up, down);
        FamilyTreeDrawing drawing = new FamilyTreeDrawing(book, Tree, shown?.Order, CentreOn);
        scroller.Content = drawing.Canvas;
        if (Tree.CutShort)
        {
            dateText.Text += " The tree is too large: some people are left out (show fewer generations).";
        }

        ScrollToCentre(drawing.FocusCentre);
    }

    // Once laid out, scroll so the box in the middle (a person or a lineage) is in view.
    private void ScrollToCentre(Point centre)
    {
        Dispatcher.UIThread.Post(() =>
        {
            scroller.Offset = new Vector(
                Math.Max(0, centre.X - scroller.Viewport.Width / 2),
                Math.Max(0, centre.Y - scroller.Viewport.Height / 2));
        }, DispatcherPriority.Background);
    }
}
