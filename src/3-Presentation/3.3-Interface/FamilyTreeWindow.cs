// FamilyTreeWindow.cs (subset 3.3 Interface)
//
// WHAT: the family tree window (format 1.13, the project owner's choice
// D2, CK3-like). It starts with the tree around one person, ancestors
// above, descendants below, spouses to the right, brothers and sisters to
// the left, and GROWS from there (0.72.0, FamilyTreeWindowGrowth.cs):
// "+" on a person shows their other relatives, "−" hides the people reached
// through them. A click selects, a double-click opens the character sheet.
// The boxes and lines are placed by subset 1.9 (FamilyTreeLayout,
// FamilyTreeGrowth) and drawn by FamilyTreeDrawing.cs.
// At the top: how many generations above and below at the start, "Back"
// (undoes the last growth), "Start from here", "Go to..." (choose anyone in
// the map), the zoom (FamilyTreeWindowZoom.cs) and the date the ages are
// given at. The mouse zooms and moves the view (FamilyTreeWindowMove.cs).
// Ctrl+Z and Ctrl+Y work here too; the tree follows any change.
// The same window also shows the HOUSE VIEW (format 1.14, spec 4): boxes
// are lineages instead of people; "Dynasties" and "People" switch between the
// two (FamilyTreeWindowHouses.cs).
// "See succession" in the Offices window shows the holders of an office in it
// (0.82.0, FamilyTreeWindowSuccession.cs).
//
// WHY ITS OWN WINDOW (the project owner's choice D1): a tree needs room;
// it can be moved to a second screen while the map stays visible. It does
// not block the main window (ToolWindows.cs); there is one at a time:
// asking for another person shows them in the open one.

using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow : Window
{
    // The generations drawn when the window opens (inferred: the CK3-like
    // view shows grandparents to grandchildren and a little more).
    private const int StartGenerations = 3;

    private readonly EditingSession session;
    private readonly NumericUpDown upBox = MakeGenerationBox();
    private readonly NumericUpDown downBox = MakeGenerationBox();
    private readonly Button backButton = new Button { Content = "Back", IsEnabled = false };
    private readonly StackPanel generationsPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private readonly InfoButton info = new InfoButton();
    private readonly TextBlock dateText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center };
    private readonly ScrollViewer scroller = new ScrollViewer
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
    };

    private FamilyTreeWindow(EditingSession session, string? focusId, string? houseFocusId)
    {
        this.session = session;
        growth = new FamilyTreeGrowth(focusId ?? "");  // FamilyTreeWindowGrowth.cs
        SelectedId = focusId ?? "";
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
        bar.Children.Add(MakeStartHereButton());  // FamilyTreeWindowGrowth.cs
        bar.Children.Add(goTo);
        bar.Children.Add(close);
        bar.Children.Add(MakeZoomControls());  // FamilyTreeWindowZoom.cs
        bar.Children.Add(info);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bar, Dock.Top);
        content.Children.Add(bar);
        // The hint gets its own line under the buttons, so it is never cut off.
        dateText.Margin = new Thickness(0, 0, 0, 8);
        dateText.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
        DockPanel.SetDock(dateText, Dock.Top);
        content.Children.Add(dateText);
        content.Children.Add(scroller);
        Content = content;
        KeyDown += OnUndoKeys;
        session.Editor.CharactersChanged += OnCharactersChanged;
        Closed += (sender, e) => session.Editor.CharactersChanged -= OnCharactersChanged;
        modeButton.Click += (sender, e) => SwitchMode();
        Redraw();
    }

    /// <summary>
    /// Opens the window without blocking the main window (ToolWindows.cs), or
    /// brings the open one to the front, on the person asked for.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="focusId">The person shown first.</param>
    /// <returns>
    /// A task that ends when the window is closed; its result is the person
    /// selected last. When the window was already open, the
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
        return session.Editor.Characters.Find(window.SelectedId) == null ? null : window.SelectedId;
    }

    // "Back": the tree before its last growth (or the lineage shown before).
    private void GoBack()
    {
        if (!ShowingHouses)
        {
            GoBackInTree();  // FamilyTreeWindowGrowth.cs
        }
        else if (visitedHouses.Count > 0)
        {
            HouseFocusId = visitedHouses.Pop();
            Redraw();
        }
    }

    // "Go to...": choose anyone (or any lineage) in the map.
    private async Task GoTo()
    {
        if (ShowingHouses)
        {
            string? lineage = await CharacterChooserWindow.ChooseAsync(this, "Show the dynasty tree of...", LineageList.MakeChooser(session));
            if (lineage != null)
            {
                CentreOnHouse(lineage);
            }

            return;
        }

        string? chosen = await CharacterChooserWindow.ChooseAsync(this, "Show the family tree of...", CharacterList.MakeChooser(session, null));
        if (chosen != null)
        {
            GoToPerson(chosen);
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
        modeButton.Content = ShowingHouses ? "People" : "Dynasties";
        generationsPanel.IsVisible = !ShowingHouses && growth.OfficeId == null;  // an office has no start person
        startHereButton.IsVisible = !ShowingHouses;
        info.Info = ShowingHouses ? HousesHelp : growth.OfficeId != null ? SuccessionHelp : PeopleHelp;
        if (ShowingHouses)
        {
            RedrawHouses();  // FamilyTreeWindowHouses.cs
            return;
        }

        RedrawPeople();  // FamilyTreeWindowGrowth.cs
    }
}
