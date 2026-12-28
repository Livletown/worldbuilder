// PartiesWindowTests.cs (tests of subset 3.3 Interface)
//
// WHAT: the Parties window, with the mouse-free ways of a user: a party typed in,
// its boxes, the form that replaces it, and the list (groups, tags, copies, dates).

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;
using static Worldbuilder.Presentation.Tests.ObjectListTests.ObjectBrowserTests;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the Parties window (see the file header).</summary>
public sealed class PartiesWindowTests
{
    /// <summary>The first party of a state makes its country too, in one undo step.</summary>
    [AvaloniaFact]
    public void A_party_can_be_the_first_thing_made()
    {
        (MainWindow window, PartiesWindow parties) = Open(null);
        MapEditor editor = window.Session!.Editor;
        Find<ComboBox>(parties, "NewPartyCountry").SelectedItem = "Valmere";
        TextBox name = Find<TextBox>(parties, "NewPartyName");
        name.Focus();
        name.Text = "Friends of the King";
        parties.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Society country = Assert.Single(editor.Societies.Societies);
        Assert.Equal(("Valmere", "st-valmere"), (country.Name, country.StateId));
        Assert.Equal("Friends of the King", Assert.Single(country.Parties).Name);
        Assert.Equal(country.Parties[0].Id, parties.SelectedId);
        Assert.Empty(SocietyCheck.Problems(country));

        Type(parties, "PartyShortName", "FK");
        Type(parties, "PartyTags", "court, old");
        Party party = editor.Societies.Societies[0].Parties[0];
        Assert.Equal("Friends of the King (FK)", party.BothNames);
        Assert.Equal(new[] { "court", "old" }, party.Tags);
        editor.Undo();
        editor.Undo();
        editor.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(editor.Societies.Societies);
        Assert.Null(parties.SelectedId);
        window.Close();
    }

    /// <summary>The form splits a party; the new one is shown, and one undo brings the old one back.</summary>
    [AvaloniaFact]
    public void A_party_splits()
    {
        Society country = PartiesWikiPictures.LongHistory();
        (MainWindow window, PartiesWindow parties) = Open(country);
        MapEditor editor = window.Session!.Editor;
        string green = country.Parties.First(one => one.ShortName == "GL").Id;
        parties.Select(green);
        PartiesWikiPictures.Tab(parties, "Before and after");
        Push(parties, "OpenReplace");
        Button replace = Find<Button>(parties, "ReplaceDo");
        Assert.False(replace.IsEnabled);
        Type(parties, "ReplaceYear", "1988");
        Find<TextBox>(parties, "ReplaceNew:0").Text = "Forest";
        Dispatcher.UIThread.RunJobs();
        Push(parties, "ReplaceMoreNew");
        Find<TextBox>(parties, "ReplaceNew:1").Text = "Rivers";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("In 1988, GL splits into Forest and Rivers.", parties.ReplaceForm!.Sentence);
        Assert.Equal("Split", replace.Content);
        Push(parties, "ReplaceDo");

        Society after = editor.Societies.Societies[0];
        Assert.Equal(1988, after.FindParty(green)!.Until);
        Assert.Equal(new[] { "Forest", "Rivers" }, MapParties.HeirsOf(after, green).Select(one => one.Name).Order());
        Assert.Contains(MapParties.HeirsOf(after, green), one => one.Id == parties.SelectedId);
        Assert.Null(parties.ReplaceForm);
        editor.Undo();
        Assert.Null(editor.Societies.Societies[0].FindParty(green)!.Until);
        window.Close();
    }

    /// <summary>The list: groups by the party before, a tag, copies, removal and the filter by year.</summary>
    [AvaloniaFact]
    public void The_list_does_what_the_other_lists_do()
    {
        Society country = PartiesWikiPictures.LongHistory();
        (MainWindow window, PartiesWindow parties) = Open(country);
        MapEditor editor = window.Session!.Editor;
        ObjectBrowser browser = parties.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
        string[] ids = { IdOf(country, "WL"), IdOf(country, "SDU") };
        browser.GetLogicalDescendants().OfType<ComboBox>().First().SelectedItem = "Party before";
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("  Social Democratic Union (SDU)", Lines(browser));
        Assert.Contains(Lines(browser), line => line.StartsWith("▾Workers' League (", StringComparison.Ordinal));

        Select(browser, ids);
        Do(browser, "Add tag...");
        TypeName(browser, "Left");
        Assert.All(ids, id => Assert.Contains("Left", editor.Societies.Societies[0].FindParty(id)!.Tags));
        Press(browser, Key.C, KeyModifiers.Control);
        Press(browser, Key.V, KeyModifiers.Control);
        Assert.Equal(country.Parties.Count + 2, editor.Societies.Societies[0].Parties.Count);
        Press(browser, Key.Delete);  // the copies are the ones selected
        Assert.Equal(country.Parties.Select(one => one.Id), editor.Societies.Societies[0].Parties.Select(one => one.Id));

        ComboBox date = browser.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource?.Cast<string>().Contains("at a number...") == true);
        date.SelectedItem = "at a number...";
        Dispatcher.UIThread.RunJobs();
        CharactersWindowTests.FindBox(browser, "a year, such as 1066").Text = "1950";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(country.Parties.Where(one => one.ExistsAt(1950)).Select(one => one.Id).Order(), browser.ShownRows.Select(row => row.Id).Order());
        window.Close();
    }

    /// <summary>The Elections window shows the parties of the year looked at, and opens this window on one of them.</summary>
    [AvaloniaFact]
    public void The_elections_window_shows_the_parties_of_the_year()
    {
        Society country = PartiesWikiPictures.LongHistory();
        (MainWindow window, PartiesWindow parties) = Open(country);
        parties.Close();
        ElectionsWindow elections = ElectionsWikiPictures.Open(window);
        elections.Pages.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(country.Parties.Where(one => one.ExistsAt(2000)).Select(one => one.Id).Order(), Columns(elections));
        elections.Desk.LookAt(1912);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(country.Parties.Where(one => one.ExistsAt(1912)).Select(one => one.Id).Order(), Columns(elections));
        window.Close();
    }

    /// <summary>The form that replaces parties stays open when the map changes, and never does what is no longer possible.</summary>
    [AvaloniaFact]
    public void The_form_follows_the_map()
    {
        Society country = PartiesWikiPictures.LongHistory();
        (MainWindow window, PartiesWindow parties) = Open(country);
        MapEditor editor = window.Session!.Editor;
        parties.Select(IdOf(country, "SDU"));
        PartiesWikiPictures.Tab(parties, "Before and after");
        Push(parties, "OpenReplace");
        Find<TextBox>(parties, "ReplaceNew:0").Text = "New Union";
        Dispatcher.UIThread.RunJobs();
        Assert.True(Find<Button>(parties, "ReplaceDo").IsEnabled);

        Society now = editor.Societies.Societies[0];
        editor.Execute(new PutSocietyCommand("Change party", SocietyEditing.WithParty(now, now.FindParty(IdOf(country, "SDU"))! with { From = 1999 })));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("New Union", Find<TextBox>(parties, "ReplaceNew:0").Text);
        Assert.False(Find<Button>(parties, "ReplaceDo").IsEnabled);
        editor.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.True(Find<Button>(parties, "ReplaceDo").IsEnabled);
        window.Close();
    }

    /// <summary>Without any election, the part Results says why it is empty, for every party.</summary>
    [AvaloniaFact]
    public void Results_say_why_there_are_none()
    {
        Society country = ReadySocieties.Make(0, "Valmere", 1900, 2000, 7) with { Elections = new List<OfficeElection>() };
        (MainWindow window, PartiesWindow parties) = Open(country);
        foreach (Party party in country.Parties)
        {
            parties.Select(party.Id);
            PartiesWikiPictures.Tab(parties, "Results");
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("No results yet", (parties.Results.Shown as TextBlock)?.Text);
        }

        window.Close();
    }

    private static IEnumerable<string> Columns(ElectionsWindow elections)
    {
        return elections.GetVisualDescendants().OfType<Button>().Where(one => (one.Name ?? "").StartsWith("Party:", StringComparison.Ordinal))
            .Select(one => one.Name!.Substring("Party:".Length)).Order();
    }

    private static string IdOf(Society country, string shortName)
    {
        return country.Parties.First(one => one.ShortName == shortName).Id;
    }

    private static (MainWindow Window, PartiesWindow Parties) Open(Society? country)
    {
        ObjectClipboard.Current = null;
        MainWindow window = WikiPictures.OpenWorld();
        if (country != null)
        {
            window.Session!.Editor.Execute(new PutSocietyCommand("Add country", country));
        }

        window.FindControl<MenuItem>("PartiesMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        return (window, window.OwnedWindows.OfType<PartiesWindow>().Single());
    }

    private static T Find<T>(Window window, string name) where T : Control
    {
        return window.GetLogicalDescendants().OfType<T>().First(one => one.Name == name);
    }

    private static void Push(Window window, string name)
    {
        Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Type(Window window, string name, string text)
    {
        TextField box = Find<TextField>(window, name);
        box.Focus();
        box.Text = text;
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }
}
