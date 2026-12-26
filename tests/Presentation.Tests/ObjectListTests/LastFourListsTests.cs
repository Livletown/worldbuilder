// LastFourListsTests.cs
//
// WHAT: tests that the functions, the leagues, the dates and the name lists
// work as the other lists do (ObjectBrowserTests.cs, ListsOfTheWindowsTests.cs):
// groups, folders, a filter, copy and paste, several removed at once, undo;
// with the mouse and the keys going through the window (RealInputTests.cs
// says why); and pictures of them (artifacts/visual-tests).

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;
using static Worldbuilder.Presentation.Tests.ObjectListTests.ObjectBrowserTests;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class LastFourListsTests
{
    [AvaloniaFact]
    public void Functions_are_grouped_filtered_copied_and_removed_together()
    {
        WithMap((session, main) =>
        {
            FunctionsWindow window = FunctionsWindow.Open(main, session, "st-f", "France", null, message => { });
            Dispatcher.UIThread.RunJobs();
            ObjectBrowser browser = BrowserOf(window);
            GroupBy(browser, "Held or vacant");
            session.Editor.ShowDate("dt-1100");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "▾Held at the date shown (1)", "  ♛ King", "▾Vacant at the date shown (2)", "  Chancellor", "  Peer" }, Lines(browser));
            session.Editor.ShowDate("dt-1200");  // the groups follow the date shown
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("▾Vacant at the date shown (3)", Lines(browser)[0]);

            browser.GetLogicalDescendants().OfType<Expander>().First().IsExpanded = true;  // the choices are folded at first
            FilterByNumber(browser, "1100");
            Assert.Equal("fn-king", Assert.Single(browser.ShownRows).Id);
            Click(window, ButtonOf(browser, "Clear"));
            GroupBy(browser, "My folders");

            Click(window, PointOf(window, browser, "Chancellor"));
            Assert.Equal("fn-chan", window.ShownFunctionId);
            window.MouseDown(PointOf(window, browser, "Peer"), MouseButton.Left, RawInputModifiers.Control);
            window.MouseUp(PointOf(window, browser, "Peer"), MouseButton.Left, RawInputModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, browser.SelectedIds.Count);
            Do(browser, "New folder with the selection...");
            TypeName(browser, "Court");
            Save(window, "lists-functions.png");
            Type(window, PhysicalKey.C, RawInputModifiers.Control);
            Type(window, PhysicalKey.V, RawInputModifiers.Control);
            Assert.Equal(5, session.Editor.Characters.FunctionsOf("st-f").Count);
            Assert.Equal("▾Court (4)", Lines(browser)[0]);  // each copy lies in its original's folder
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);  // the copies are selected
            Assert.Equal(3, session.Editor.Characters.FunctionsOf("st-f").Count);
            Type(window, PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(5, session.Editor.Characters.FunctionsOf("st-f").Count);
            Assert.DoesNotContain(browser.AvailableActions(), action => action.Text == "Add tag...");
        });
    }

    [AvaloniaFact]
    public void Leagues_are_joined_grouped_copied_and_removed_in_the_states_window()
    {
        WithMap((session, main) =>
        {
            _ = StatesWindow.ShowAsync(main, session, "at-s", "st-f", message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            window.Height = 1000;
            window.GetLogicalDescendants().OfType<SectionTabs>().Single().Select("Relations");
            Dispatcher.UIThread.RunJobs();
            ObjectBrowser browser = LeaguesOf(window);
            Assert.Equal(new[] { "Hansa", "Alpine pact", "Rhone league" }, Lines(browser));  // France's own first
            Assert.Equal("member from 1100", browser.ShownRows[0].Note);
            Assert.Equal("lg-hansa", browser.SelectedRow!.Id);

            // Typing kept while the list is used, and France joins the league picked.
            Select(browser, "lg-rhone");
            CharactersWindowTests.FindBox(window, "joins at").Text = "1150";
            CharactersWindowTests.Press(window, "Join");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1150, Assert.Single(session.Editor.Characters.FindLeague("lg-rhone")!.Members).Span.Start);
            Expander choices = browser.GetLogicalDescendants().OfType<Expander>().First();
            choices.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            GroupBy(browser, "This state's part");
            Assert.Equal(new[] { "▾Member at another time (2)", "  Hansa", "  Rhone league", "▾Never a member (1)", "  Alpine pact" }, Lines(browser));
            session.Editor.ShowDate("dt-1100");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("▾Member at another time (1)", Lines(browser).First(line => line.Contains("another")));
            browser.BringIntoView();
            Save(window, "lists-leagues.png");

            Select(browser, "lg-rhone", "lg-alps");
            Press(browser, Key.C, KeyModifiers.Control);
            Press(browser, Key.V, KeyModifiers.Control);
            Assert.Equal(5, session.Editor.Characters.Leagues.Count);
            Assert.Equal(2, browser.SelectedIds.Count);
            CharactersWindowTests.Press(window, "Remove these 2 leagues");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Alpine pact", "Hansa", "Rhone league" }, session.Editor.Characters.Leagues.Select(league => league.Name).Order());
        });
    }

    [AvaloniaFact]
    public void Searching_leagues_does_not_stop_the_details_from_following_the_map()
    {
        WithMap((session, main) =>
        {
            _ = StatesWindow.ShowAsync(main, session, "at-s", "st-f", message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            window.GetLogicalDescendants().OfType<SectionTabs>().Single().Select("Relations");
            Dispatcher.UIThread.RunJobs();
            ObjectBrowser browser = LeaguesOf(window);
            browser.SearchText = "alp";
            Dispatcher.UIThread.RunJobs();
            Select(browser, "lg-alps");
            session.Editor.Execute(new RemoveLeaguesCommand(new[] { "lg-hansa" }));
            session.Editor.Undo();
            session.Editor.Execute(new AddRelationKindCommand(new RelationKind("rk-2", "Trade pact", new MapColour(9, 9, 9))));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("alp", LeaguesOf(window).SearchText);  // the same list, still searched
            Assert.Contains(window.GetLogicalDescendants().OfType<ComboBox>(), box => box.ItemsSource?.Cast<object>().Any(item => item.ToString() == "Trade pact") == true);
        });
    }

    [AvaloniaFact]
    public void Dates_have_a_window_with_periods_folders_and_several_deleted()
    {
        WithMap((session, main) =>
        {
            MapEditor editor = session.Editor;
            main.FindControl<MenuItem>("AllDatesMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            DatesWindow window = Assert.IsType<DatesWindow>(Assert.Single(main.OwnedWindows));
            ObjectBrowser browser = BrowserOf(window);
            GroupBy(browser, "Period");
            Assert.Equal(new[] { "▾Old reign (2)", "  Coronation", "  Year 1100", "Year 1200" }, Lines(browser));
            GroupBy(browser, "Hundred numbers");
            Assert.Equal(new[] { "▾1000 to 1099 (1)", "  Coronation", "▾1100 to 1199 (1)", "  Year 1100", "▾1200 to 1299 (1)", "  Year 1200" }, Lines(browser));

            // A click selects; a double click shows the map at that date.
            Point at = PointOf(window, browser, "Year 1100");
            Click(window, at);
            Assert.Null(editor.ShownDateId);
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Click(window, at);
            Assert.Equal("dt-1100", editor.ShownDateId);
            Save(window, "lists-dates.png");
            CharactersWindowTests.Press(window, "Start");
            Assert.Null(editor.ShownDateId);

            CharactersWindowTests.FindBox(browser, "first number").Text = "1100";
            CharactersWindowTests.FindBox(browser, "last number").Text = "1200";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "dt-1100", "dt-1200" }, browser.ShownRows.Select(row => row.Id));
            Type(window, PhysicalKey.A, RawInputModifiers.Control);
            Type(window, PhysicalKey.C, RawInputModifiers.Control);
            Type(window, PhysicalKey.V, RawInputModifiers.Control);
            Assert.Equal(5, editor.Timed.Timeline.Dates.Count);
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal(3, editor.Timed.Timeline.Dates.Count);
            Click(window, PointOf(window, browser, "Year 1100"));
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Null(editor.Timed.Timeline.Find("dt-1100"));
            Type(window, PhysicalKey.Z, RawInputModifiers.Control);
            Assert.NotNull(editor.Timed.Timeline.Find("dt-1100"));
        });
    }

    [AvaloniaFact]
    public void Name_lists_have_folders_copies_and_an_undo_of_their_own()
    {
        WithMap((session, main) =>
        {
            NameLibrary library = NameLibrary.Empty
                .WithList(NameList.Empty("Runian").With(NameKind.StateName, new[] { "Runios", "Estval" }))
                .WithList(NameList.Empty("Elven").With(NameKind.MaleFirstName, new[] { "Aelar" }).With(NameKind.StateName, new[] { "Silvan" }))
                .WithList(NameList.Empty("Dwarven").With(NameKind.MaleFirstName, new[] { "Borin" }))
                .WithDefaultList("Elven");
            NameListKeeper keeper = new NameListKeeper(new NameListsInMemory(library));
            _ = NameListsWindow.ShowAsync(main, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow window = Assert.IsType<NameListsWindow>(Assert.Single(main.OwnedWindows));
            ObjectBrowser browser = BrowserOf(window);
            GroupBy(browser, "Kind of names");
            Assert.Equal(new[] { "▾Male first names (2)", "  Elven", "  Dwarven", "▾State names (2)", "  Runian", "  Elven" }, Lines(browser));
            ComboBox holding = browser.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource?.Cast<object>().Contains("any names") == true);
            holding.SelectedItem = "state names";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Elven", "Runian" }, browser.ShownRows.Select(row => row.Id));
            holding.SelectedIndex = 0;
            GroupBy(browser, "My folders");

            // The count follows the names typed, once another list is clicked.
            Click(window, PointOf(window, browser, "Dwarven"));
            CharactersWindowTests.FindBox(window, "Male first names").Text = "Borin\nDurin";
            Click(window, PointOf(window, browser, "Elven"));
            Assert.Equal("2 names", browser.ShownRows.Single(row => row.Id == "Dwarven").Detail);
            Assert.Equal("Elven", CharactersWindowTests.FindBox(window, "List name").Text);

            Select(browser, "Elven", "Dwarven");
            Do(browser, "New folder with the selection...");
            TypeName(browser, "Old peoples");
            Save(window, "lists-names.png");
            Click(window, PointOf(window, browser, "Old peoples"));
            Type(window, PhysicalKey.C, RawInputModifiers.Control);
            Type(window, PhysicalKey.V, RawInputModifiers.Control);
            Assert.Equal(new[] { "Runian", "Elven", "Dwarven", "Elven (2)", "Dwarven (2)" }, window.Working.ListNames());
            Assert.NotNull(window.Working.Folders.PlaceOf("Dwarven (2)"));

            // Everything removed, then taken back step by step.
            Type(window, PhysicalKey.A, RawInputModifiers.Control);
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Empty(window.Working.Lists);
            Type(window, PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal(new[] { "Runian", "Elven", "Dwarven", "Elven (2)", "Dwarven (2)" }, window.Working.ListNames());
            Assert.Equal("Elven", window.Working.DefaultListName);
            Assert.NotNull(window.Working.Folders.PlaceOf("Elven"));
            Select(browser, "Elven (2)");
            CharactersWindowTests.FindBox(window, "State names").Text = "Silvan\nLorien";  // edited since: it stays
            Press(browser, Key.Z, KeyModifiers.Control);
            Assert.Equal(new[] { "Runian", "Elven", "Dwarven", "Elven (2)" }, window.Working.ListNames());
            Press(browser, Key.Z, KeyModifiers.Control);
            Assert.Empty(window.Working.Folders.Folders);
            window.Close();
            Assert.Equal(4, keeper.Library.Lists.Count);
        });
    }

    // Opens a small map with two states, functions, leagues, three dates and a period.
    internal static void WithMap(Action<EditingSession, MainWindow> test)
    {
        ObjectClipboard.Current = null;
        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = main.Session!.Editor;
            Done(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new[] { new LinkKind("lk-1", "Vassal", false) }, new[]
            {
                new PoliticalState("st-f", "France", new MapColour(40, 70, 200), null, null),
                new PoliticalState("st-b", "Burgundy", new MapColour(170, 40, 60), null, null),
            }))));
            Done(editor.Execute(new AddCharacterCommand(new Character("louis", "Louis"))));
            Done(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-f", "King") { IsHeadOfState = true })));
            Done(editor.Execute(new AddFunctionCommand(new StateFunction("fn-chan", "st-f", "Chancellor"))));
            Done(editor.Execute(new AddFunctionCommand(new StateFunction("fn-peer", "st-f", "Peer") { Seats = 12 })));
            Done(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "louis", "fn-king") { Start = 1080, End = 1110 })));
            Done(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-1", "Alliance", new MapColour(40, 160, 90)))));
            LeagueMember france = new LeagueMember("st-f") { Span = new DatedSpan(1100, null) };
            Done(editor.Execute(new AddLeagueCommand(new League("lg-rhone", "Rhone league", "rk-1", new LeagueMember[0]))));
            Done(editor.Execute(new AddLeagueCommand(new League("lg-hansa", "Hansa", "rk-1", new[] { france, new LeagueMember("st-b") }))));
            Done(editor.Execute(new AddLeagueCommand(new League("lg-alps", "Alpine pact", "rk-1", new LeagueMember[0]))));
            Done(editor.Execute(new AddDateCommand(new HistoryDate("dt-1050", "Coronation", 1050))));
            Done(editor.Execute(new AddDateCommand(new HistoryDate("dt-1100", "Year 1100", 1100))));
            Done(editor.Execute(new AddDateCommand(new HistoryDate("dt-1200", "Year 1200", 1200))));
            Done(editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-1", "Old reign", new TimelineDate(1050), new TimelineDate(1150)))));
            editor.ShowDate(null);
            Dispatcher.UIThread.RunJobs();
            test(main.Session!, main);
        }
        finally
        {
            main.Close();
        }
    }

    private static void Done(CommandResult result)
    {
        Assert.True(result.WasDone, result.RefusalReason);
    }

    internal static ObjectBrowser BrowserOf(Window window)
    {
        return window.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
    }

    // The States window has two lists: the states, and the leagues in the details.
    internal static ObjectBrowser LeaguesOf(Window window)
    {
        return window.GetLogicalDescendants().OfType<ObjectBrowser>().Single(browser => browser.GetLogicalDescendants().OfType<TextBox>()
            .Any(box => ToolTip.GetTip(box) as string == "A league or a kind of relation"));
    }

    internal static void GroupBy(ObjectBrowser browser, string name)
    {
        browser.GetLogicalDescendants().OfType<ComboBox>().First().SelectedItem = name;
        Dispatcher.UIThread.RunJobs();
    }

    private static void FilterByNumber(ObjectBrowser browser, string number)
    {
        ComboBox date = browser.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource?.Cast<object>().Contains("at a number...") == true);
        date.SelectedItem = "at a number...";
        Dispatcher.UIThread.RunJobs();
        CharactersWindowTests.FindBox(browser, "a year, such as 1066").Text = number;
        Dispatcher.UIThread.RunJobs();
    }

    private static Button ButtonOf(ObjectBrowser browser, string content)
    {
        return browser.GetLogicalDescendants().OfType<Button>().First(button => ButtonWords.Of(button) == content);
    }

    private static void Click(Window window, Button button)
    {
        window.CaptureRenderedFrame()?.Dispose();  // lays the button out
        Click(window, button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value);
    }

    internal static void Click(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    internal static void Type(Window window, PhysicalKey key, RawInputModifiers modifiers)
    {
        window.KeyPressQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Save(Window window, string file)
    {
        Dispatcher.UIThread.RunJobs();
        RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, file);
    }
}
