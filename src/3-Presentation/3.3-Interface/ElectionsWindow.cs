// ElectionsWindow.cs (subset 3.3 Interface)
//
// WHAT: the Elections window (World menu, 0.90.0, the project owner's request):
// simulates the people of a country, their opinion, polls and elections.
//   - at the top, which country (ElectionsWindowCountry.cs);
//   - on the left, its settings: five pages, each one answering one question:
//     who lives there (ElectionsPeople.cs), how they change from one year to the
//     next (ElectionsChanges.cs), who likes which party
//     (ElectionsParties.cs), what they vote for and how (ElectionsOffices.cs),
//     and what moves the opinion (ElectionsOpinion.cs);
//   - on the right, always in view, what comes out (ElectionsResults.cs).
// The simulation is in subsets 1.18 and 1.19; ElectionDesk.cs joins them.
//
// WHY A NEW COUNTRY IS NEVER EMPTY: the ready-made ones run at once, so the user
// changes something that works instead of filling forty boxes to see a first
// result.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Elections window (see the file header).</summary>
public sealed partial class ElectionsWindow : Window
{
    private readonly ElectionDesk desk;
    private readonly ElectionsPeople people;
    private readonly ElectionsParties parties;
    private readonly ElectionsOffices offices;
    private readonly ElectionsChanges changes;
    private readonly ElectionsOpinion opinion;
    private readonly ElectionsResults results;
    private readonly TabControl pages = new TabControl { Padding = new Thickness(0) };
    private readonly Grid work = new Grid { ColumnDefinitions = new ColumnDefinitions("1.02*,12,1.2*") };
    private Button? firstYear;  // "+ Year", as long as the country has none
    private readonly ContentControl start = new ContentControl();

    private ElectionsWindow(EditingSession session, Action<string> status)
    {
        desk = new ElectionDesk(session, status);
        people = new ElectionsPeople(desk);
        parties = new ElectionsParties(desk);
        offices = new ElectionsOffices(desk);
        changes = new ElectionsChanges(desk);
        opinion = new ElectionsOpinion(desk);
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
            models = null;
            ShowCountry();
        };
        desk.Refused += (sender, e) => ShowCountries();  // the state box shows again what the map says
        people.ChangesRequested += (sender, id) =>
        {
            changes.Open(id);
            ShowPage(changes);
        };
        changes.ChartRequested += (sender, id) => results.ShowTrait(id);
        offices.ModelsRequested += (sender, e) => ShowModels();
        offices.ElectionOpened += (sender, id) => results.Look(id);
        results.ElectionChosen += (sender, id) => offices.Open(id);
        desk.YearChanged += (sender, e) => parties.Refresh();  // the table shows the parties of that year
        desk.SettingsYearChanged += (sender, e) => ShowSettingsYear();
        parties.PartyRequested += (sender, id) => PartiesWindow.Open(ToolWindows.MainOf(this), session, id, status);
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

    /// <summary>The five pages (for tests).</summary>
    internal TabControl Pages
    {
        get { return pages; }
    }

    /// <summary>The page People (for tests).</summary>
    internal ElectionsPeople People
    {
        get { return people; }
    }

    /// <summary>The page Changes (for tests).</summary>
    internal ElectionsChanges Changes
    {
        get { return changes; }
    }

    /// <summary>The page Elections (for tests).</summary>
    internal ElectionsOffices Offices
    {
        get { return offices; }
    }

    /// <summary>The historical models (for tests); null when they are not shown.</summary>
    internal HistoricalModelsForm? Models
    {
        get { return models; }
    }

    /// <summary>The right half (for tests).</summary>
    internal ElectionsResults Results
    {
        get { return results; }
    }

    /// <summary>
    /// Shows the election of an office. When it has none, it is added to the country of its state; without
    /// a country, the form that makes one is shown, with this office ticked.
    /// </summary>
    /// <param name="officeId">The office.</param>
    internal void ShowOffice(string officeId)
    {
        List<Society> all = new List<Society>(desk.Editor.Societies.Societies);
        StateFunction? office = desk.Editor.Characters.FindFunction(officeId);
        Society? country = all.Find(one => new List<OfficeElection>(one.Elections).Exists(election => election.OfficeId == officeId))
            ?? all.Find(one => office != null && one.StateId == office.StateId);
        if (office == null || country == null)
        {
            AskState(officeId);
            return;
        }

        desk.Open(country.Id);
        ShowPage(offices);
        OfficeElection? election = new List<OfficeElection>(country.Elections).Find(one => one.OfficeId == officeId);
        if (election == null)
        {
            offices.Add(office, 0);
        }
        else
        {
            offices.Open(election.Id);
            results.Look(election.Id);
        }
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
        if (asking)
        {
            models?.FollowMap();
        }

        if (!any && !asking)
        {
            start.Content = StartChoices();
        }

        people.Refresh();
        changes.Refresh();
        parties.Refresh();
        offices.Refresh();
        opinion.Refresh();
        ShowFirstYearButton();
    }

    private Control MakeContent()
    {
        AddPage("People", people);
        AddPage("Changes", changes);
        AddPage("Parties", parties);
        AddPage("Elections", offices);
        AddPage("Opinion", opinion);
        GridSplitter split = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, Background = Avalonia.Media.Brushes.Transparent };
        Border line = new Border { Width = 1, HorizontalAlignment = HorizontalAlignment.Center, IsHitTestVisible = false };
        UiColours.Paint(line, Border.BackgroundProperty, UiColours.LineBrush);
        Grid.SetColumn(split, 1);
        Grid.SetColumn(line, 1);
        Grid.SetColumn(results, 2);
        work.Children.Add(pages);
        firstYear = YearsBar.AddButton(desk);
        firstYear.HorizontalAlignment = HorizontalAlignment.Right;
        firstYear.VerticalAlignment = VerticalAlignment.Top;
        work.Children.Add(firstYear);
        pages.SelectionChanged += (sender, e) => ShowFirstYearButton();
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

    // The settings of a year are chosen: the results show the vote nearest to it, where they are felt.
    private void ShowSettingsYear()
    {
        if (desk.SettingsYear is double year)
        {
            results.LookAround(year);
        }
    }

    // Before a first year is added, settings that change with time need no more than this button, beside the names of the pages.
    private void ShowFirstYearButton()
    {
        bool isOnPage = (pages.SelectedItem as TabItem)?.Content is Control page && (page == changes || page == parties || page == opinion);
        firstYear!.IsVisible = isOnPage && desk.Society is Society society && society.Dated.Count == 0;
    }

    // Opens one of the pages.
    private void ShowPage(Control page)
    {
        foreach (object? item in pages.Items)
        {
            if (item is TabItem tab && ReferenceEquals(tab.Content, page))
            {
                pages.SelectedItem = tab;
            }
        }
    }

    private void AddPage(string name, Control page)
    {
        pages.Items.Add(new TabItem { Header = name, Content = page, FontSize = 15, MinHeight = 32, Padding = new Thickness(10, 0) });
        page.SetValue(FontSizeProperty, 14.0);  // the size of the header above is not for the page
    }
}
