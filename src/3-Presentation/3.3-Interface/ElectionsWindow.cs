// ElectionsWindow.cs (subset 3.3 Interface)
//
// WHAT: the Elections window (World menu, 0.90.0, the project owner's request):
// simulates the people of a country, their opinion, polls and elections.
//   - at the top, which country (ElectionsWindowCountry.cs);
//   - on the left, its settings: four pages, each one answering one question:
//     who lives there (ElectionsPeople.cs), who likes which party
//     (ElectionsParties.cs), what they vote for and how (ElectionsOffices.cs),
//     and what is left to chance (ElectionsChance.cs);
//   - on the right, always in view, what comes out (ElectionsResults.cs).
// The simulation is in subsets 1.18 and 1.19; ElectionDesk.cs joins them.
//
// WHY A NEW COUNTRY IS NEVER EMPTY: the ready-made ones run at once, so the user
// changes something that works instead of filling forty boxes to see a first
// result.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Elections window (see the file header).</summary>
public sealed partial class ElectionsWindow : Window
{
    private readonly ElectionDesk desk;
    private readonly ElectionsPeople people;
    private readonly ElectionsParties parties;
    private readonly ElectionsOffices offices;
    private readonly ElectionsChance chance;
    private readonly ElectionsResults results;
    private readonly TabControl pages = new TabControl { Padding = new Thickness(0) };
    private readonly Grid work = new Grid { ColumnDefinitions = new ColumnDefinitions("1.02*,12,1.2*") };
    private readonly ContentControl start = new ContentControl();

    private ElectionsWindow(EditingSession session, Action<string> status)
    {
        desk = new ElectionDesk(session, status);
        people = new ElectionsPeople(desk);
        parties = new ElectionsParties(desk);
        offices = new ElectionsOffices(desk);
        chance = new ElectionsChance(desk);
        results = new ElectionsResults(desk);
        Title = "Elections";
        Width = 1240;
        Height = 780;
        MinWidth = 900;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeContent();
        desk.Opened += (sender, e) =>
        {
            asking = false;
            ShowCountry();
        };
        desk.Refused += (sender, e) => ShowCountries();  // the state box shows again what the map says
        offices.ElectionOpened += (sender, id) => results.Look(id);
        results.ElectionChosen += (sender, id) => offices.Open(id);
        UndoKeys.Listen(this, session, status);
        Closed += (sender, e) => desk.Stop();
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown.</returns>
    public static ElectionsWindow Open(Window main, EditingSession session, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(session);
        ElectionsWindow? open = ToolWindows.FindOpen<ElectionsWindow>(main, window => window.desk.Session == session);
        if (open != null)
        {
            open.Activate();
            return open;
        }

        ElectionsWindow opened = new ElectionsWindow(session, status);
        opened.Refresh();
        ToolWindows.FollowChanges(opened, session.Editor, opened.Refresh);
        _ = ToolWindows.ShowBeside(opened, main);  // nothing to read when it closes
        return opened;
    }

    /// <summary>What the parts of the window share (for tests).</summary>
    internal ElectionDesk Desk
    {
        get { return desk; }
    }

    /// <summary>The four pages (for tests).</summary>
    internal TabControl Pages
    {
        get { return pages; }
    }

    /// <summary>The page People (for tests).</summary>
    internal ElectionsPeople People
    {
        get { return people; }
    }

    /// <summary>The page Elections (for tests).</summary>
    internal ElectionsOffices Offices
    {
        get { return offices; }
    }

    /// <summary>The right half (for tests).</summary>
    internal ElectionsResults Results
    {
        get { return results; }
    }

    // Shows the map as it is now.
    private void Refresh()
    {
        desk.Refresh();
        ShowCountry();
    }

    private void ShowCountry()
    {
        ShowCountries();  // ElectionsWindowCountry.cs
        bool any = desk.Society != null;
        work.IsVisible = any && !asking;
        start.IsVisible = !work.IsVisible;
        if (!any && !asking)
        {
            start.Content = StartChoices();
        }

        people.Refresh();
        parties.Refresh();
        offices.Refresh();
        chance.Refresh();
    }

    private Control MakeContent()
    {
        AddPage("People", people);
        AddPage("Parties", parties);
        AddPage("Elections", offices);
        AddPage("Chance", chance);
        GridSplitter split = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, Background = Avalonia.Media.Brushes.Transparent };
        Border line = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
        UiColours.Paint(line, Border.BackgroundProperty, UiColours.LineBrush);
        Grid.SetColumn(split, 1);
        Grid.SetColumn(line, 1);
        Grid.SetColumn(results, 2);
        work.Children.Add(pages);
        work.Children.Add(split);
        work.Children.Add(line);
        work.Children.Add(results);

        Control top = MakeCountryBar();
        DockPanel.SetDock(top, Dock.Top);
        Grid body = new Grid();
        body.Children.Add(work);
        body.Children.Add(start);
        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        content.Children.Add(top);
        content.Children.Add(body);
        return content;
    }

    private void AddPage(string name, Control page)
    {
        pages.Items.Add(new TabItem { Header = name, Content = page, FontSize = 15, MinHeight = 32, Padding = new Thickness(10, 0) });
        page.SetValue(FontSizeProperty, 14.0);  // the size of the header above is not for the page
    }
}
