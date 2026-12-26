// LastFourListsReviewTests.cs
//
// WHAT: tests of the mistakes the review of 0.59.0 found in the lists of
// functions, leagues, dates and name lists: something else than the selected
// line removed, typing lost, a search cleared, the keyboard lost.
//
// WHY BESIDE LastFourListsTests.cs: those tests show what each list does;
// these ones what must never happen again. They use its small map.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Xunit;
using static Worldbuilder.Presentation.Tests.ObjectListTests.LastFourListsTests;
using static Worldbuilder.Presentation.Tests.ObjectListTests.ObjectBrowserTests;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class LastFourListsReviewTests
{
    [AvaloniaFact]
    public void Deleting_a_folder_of_name_lists_never_deletes_the_lists()
    {
        WithMap((session, main) =>
        {
            FolderBook folders = FolderBook.Empty.WithFolder(new ListFolder("fd-1", FolderLists.NameLists, "Old")).WithPlaced(new[] { "Elven", "Dwarven" }, "fd-1");
            NameLibrary library = NameLibrary.Empty.WithList(NameList.Empty("Runian")).WithList(NameList.Empty("Elven")).WithList(NameList.Empty("Dwarven"));
            NameListsWindow window = OpenNames(main, library.WithFolders(folders).WithDefaultList("Dwarven"));
            ObjectBrowser browser = BrowserOf(window);
            Click(window, PointOf(window, browser, "Runian"));
            CharactersWindowTests.FindBox(window, "State names").Text = "Runios";
            Click(window, PointOf(window, browser, "Old"));
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal(3, window.Working.Lists.Count);
            Assert.Empty(window.Working.Folders.Folders);

            // The count follows a paste; the word "default" follows the box, and a default chosen since stays.
            Select(browser, "Runian");
            window.AddNames(new[] { NameKind.StateName }, new[] { "Estval", "Norrland" });
            Assert.Equal("3 names", browser.ShownRows.Single(row => row.Id == "Runian").Detail);
            Select(browser, "Dwarven");
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            ComboBox defaults = window.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource?.Cast<object>().Contains("(the first list)") == true);
            defaults.SelectedItem = "Elven";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("default", browser.ShownRows.Single(row => row.Id == "Elven").Note);
            Press(browser, Key.Z, KeyModifiers.Control);
            Assert.Equal(3, window.Working.Lists.Count);
            Assert.Equal("Elven", window.Working.DefaultListName);
            window.Close();
        });
    }

    [AvaloniaFact]
    public void An_empty_folder_of_functions_stays_selected_when_the_date_changes()
    {
        WithMap((session, main) =>
        {
            session.Editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.Functions("st-f"), "Court"), new List<string>()));
            FunctionsWindow window = FunctionsWindow.Open(main, session, "st-f", "France", null, message => { });
            Dispatcher.UIThread.RunJobs();
            Click(window, PointOf(window, BrowserOf(window), "Court"));
            session.Editor.ShowDate("dt-1100");
            session.Editor.Execute(new AddFunctionCommand(new StateFunction("fn-new", "st-f", "Marshal")));  // the whole window follows
            Dispatcher.UIThread.RunJobs();
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal(4, session.Editor.Characters.FunctionsOf("st-f").Count);
            Assert.Empty(session.Editor.Folders.Folders);
        });
    }

    [AvaloniaFact]
    public void A_function_name_typed_stays_while_searching_and_changing_the_date()
    {
        WithMap((session, main) =>
        {
            FunctionsWindow window = FunctionsWindow.Open(main, session, "st-f", "France", "fn-king", message => { });
            Dispatcher.UIThread.RunJobs();
            TextBox name = window.GetLogicalDescendants().OfType<TextBox>().First(box => box.Text == "King");
            name.Text = "Emperor";
            BrowserOf(window).SearchText = "peer";
            session.Editor.ShowDate("dt-1100");
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBox>(), box => box.Text == "Emperor");
            Assert.Equal("fn-king", window.ShownFunctionId);
        });
    }

    [AvaloniaFact]
    public void Leagues_keep_their_search_and_hidden_folders_and_the_keyboard()
    {
        WithMap((session, main) =>
        {
            session.Editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.Leagues, "Old") { Hidden = true }, new[] { "lg-hansa" }));
            _ = StatesWindow.ShowAsync(main, session, "at-s", "st-f", message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            window.Height = 700;  // small on purpose: the list must be scrolled to before a click reaches it
            window.GetLogicalDescendants().OfType<SectionTabs>().Single().Select("Relations");
            Dispatcher.UIThread.RunJobs();
            ObjectBrowser leagues = LeaguesOf(window);
            Assert.Equal(new[] { "Alpine pact", "Rhone league" }, Lines(leagues));  // the Hansa stays hidden
            leagues.SearchText = "alp";
            Select(window.GetLogicalDescendants().OfType<ObjectBrowser>().First(browser => browser != leagues), "st-b");
            Assert.Equal("alp", leagues.SearchText);

            Click(window, PointOf(window, leagues, "Alpine pact"));
            Type(window, PhysicalKey.C, RawInputModifiers.Control);
            Type(window, PhysicalKey.V, RawInputModifiers.Control);
            Assert.Equal(4, session.Editor.Characters.Leagues.Count);
            Type(window, PhysicalKey.Delete, RawInputModifiers.None);
            Assert.Equal(3, session.Editor.Characters.Leagues.Count);
            Assert.NotNull(session.Editor.Characters.FindLeague("lg-alps"));
        });
    }

    [AvaloniaFact]
    public void Leaving_a_league_keeps_a_member_added_elsewhere_meanwhile()
    {
        WithMap((session, main) =>
        {
            _ = StatesWindow.ShowAsync(main, session, "at-s", "st-f", message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            CharactersWindowTests.FindBox(window, "leaves at").Text = "1250";
            Dispatcher.UIThread.RunJobs();
            League hansa = session.Editor.Characters.FindLeague("lg-hansa")!;
            LeagueMember old = new LeagueMember("st-f") { Span = new DatedSpan(900, 950) };
            session.Editor.Execute(new ChangeLeagueCommand(hansa.WithMember(old), "Join league"));
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(window, "Leave");
            IReadOnlyList<LeagueMember> members = session.Editor.Characters.FindLeague("lg-hansa")!.Members;
            Assert.Equal(3, members.Count);
            Assert.Contains(members, member => member.Span.End == 1250);
        });
    }

    [AvaloniaFact]
    public void Hundreds_before_the_year_0_are_in_order_and_a_date_without_a_next_number_is_refused()
    {
        WithMap((session, main) =>
        {
            MapEditor editor = session.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-a", "Fall", -50)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-b", "Rise", -250)));
            _ = DatesWindow.ShowAsync(main, session, message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            GroupBy(BrowserOf(window), "Hundred numbers");
            Assert.Equal(new[] { "▾-300 to -201 (1)", "  Rise", "▾-100 to -1 (1)", "  Fall" }, Lines(BrowserOf(window)).Take(4));

            HistoryDate last = new HistoryDate("dt-z", "The very end", double.MaxValue);
            editor.Execute(new AddDateCommand(last));
            Assert.False(editor.Execute(new PasteDatesCommand(new[] { last })).WasDone);
        });
    }

    private static NameListsWindow OpenNames(MainWindow main, NameLibrary library)
    {
        _ = NameListsWindow.ShowAsync(main, new NameListKeeper(new NameListsInMemory(library)), message => { });
        Dispatcher.UIThread.RunJobs();
        return Assert.IsType<NameListsWindow>(Assert.Single(main.OwnedWindows));
    }
}
