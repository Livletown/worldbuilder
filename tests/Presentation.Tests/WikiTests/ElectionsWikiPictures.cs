// ElectionsWikiPictures.cs (for docs/wiki)
//
// WHAT: takes the pictures of the Elections window for the wiki, in the same
// way as WikiPictures.cs, on ready-made countries with a fixed luck.

using System;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Look;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Takes the pictures of the Elections window (see the file header).</summary>
public sealed class ElectionsWikiPictures
{
    /// <summary>The first cards, then each page.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_elections_window()
    {
        MainWindow window = WikiPictures.OpenWorld();
        ElectionsWindow elections = Open(window);
        WikiPictures.Save(elections, "elections-start");

        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", ReadySocieties.Make(0, "Valmere", 1900, 2000, 7)));
        Wait(elections);
        WikiPictures.Save(elections, "elections-people");
        elections.People.Toggle(elections.Desk.Society!.Traits[2].Id);
        Wait(elections);
        WikiPictures.Save(elections, "elections-trait");
        elections.Pages.SelectedIndex = 1;
        elections.Changes.Open(elections.Desk.Society!.Traits.First(one => one.Name == "Religion").Id);
        Wait(elections);
        WikiPictures.Save(elections, "elections-changes");
        elections.Changes.Open(elections.Desk.Society!.Traits[0].Id);
        WikiPictures.Save(elections, "elections-changes-ages");
        elections.Pages.SelectedIndex = 2;
        WikiPictures.Save(elections, "elections-parties");
        elections.Pages.SelectedIndex = 4;
        WikiPictures.Save(elections, "elections-opinion");

        Society reforms = ReadySocieties.Make(1, "Estval", 1800, 1950, 3);
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", reforms));
        elections.Desk.Open(reforms.Id);
        elections.Pages.SelectedIndex = 3;
        elections.Height = 940;  // tall enough for the blocks
        Wait(elections);
        WikiPictures.Save(elections, "elections-laws");
        window.Close();
    }

    /// <summary>Settings that change through time: a small country, then one with many traits, in both themes.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_years_of_settings()
    {
        MainWindow window = WikiPictures.OpenWorld();
        ElectionsWindow elections = Open(window);
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 2000, 7);
        string party = society.Parties[0].Id;
        TraitValue[] faiths = society.Traits.First(one => one.Name == "Religion").Values.ToArray();
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", society));
        elections.Pages.SelectedIndex = 4;
        Wait(elections);
        WikiPictures.Save(elections, "elections-no-year");
        elections.Desk.AddSettingsYear();
        elections.Desk.ChangeSettings("Change", now => now with { Swings = 2 });
        elections.Desk.AddSettingsYear();
        elections.Desk.MoveSettingsYear(1980);
        elections.Desk.ChangeSettings("Change", now => now with { WearOfPower = 6, Leanings = now.Leanings.With(party + "|" + faiths[0].Id, -2).With(party + "|" + faiths[1].Id, 3) });
        Wait(elections);
        WikiPictures.Save(elections, "elections-years");
        elections.Pages.SelectedIndex = 1;
        Wait(elections);
        WikiPictures.Save(elections, "years-changes");
        elections.Pages.SelectedIndex = 2;
        Wait(elections);
        WikiPictures.Save(elections, "elections-years-parties");

        PartiesWindow parties = PartiesWindow.Open(window, window.Session!, party, _ => { });
        Dispatcher.UIThread.RunJobs();
        PartiesWikiPictures.Tab(parties, "Supporters");
        parties.GetVisualDescendants().OfType<RadioButton>().Single(one => one.Name == "SettingsOf:1980").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        WikiPictures.Save(parties, "years-supporters");
        parties.Close();

        Society many = ManyTraitsPictures.Country();
        foreach (double year in new[] { 1920.0, 1935, 1950, 1965, 1980, 1990 })
        {
            many = DatedEditing.Written(DatedEditing.WithYear(many, year), year, now => now with { Leanings = now.Leanings.With(many.Parties[0].Id + "|" + many.Traits[1].Values[0].Id, 3 - (year / 1000)) });
        }

        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", many));
        elections.Desk.Open(many.Id);
        elections.Desk.ShowSettingsOf(1950);
        Wait(elections);
        WikiPictures.Save(elections, "years-many");
        Application.Current!.RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        try
        {
            Dispatcher.UIThread.RunJobs();
            WikiPictures.Save(elections, "years-many-light");
        }
        finally
        {
            Application.Current!.RequestedThemeVariant = Worldbuilder.Presentation.Look.UiThemes.CartographerVariant;
        }

        window.Close();
    }

    /// <summary>Men and women vote, only men can be elected: the two rules, then who was elected.</summary>
    [AvaloniaFact]
    public void Pictures_of_who_can_be_elected()
    {
        MainWindow window = WikiPictures.OpenWorld();
        ElectionsWindow elections = Open(window);
        elections.Width = 1240;
        elections.Height = 1000;
        Press(elections, "Start:models");
        Select(elections, "Model:new-zealand");
        WikiPictures.Save(elections, "models-sitting");
        Press(elections, "UseModel");
        Wait(elections);
        elections.Pages.SelectedIndex = 3;
        Wait(elections);
        elections.Offices.SittingBoard!.BringIntoView();
        WikiPictures.Save(elections, "elections-sitting");
        elections.GetVisualDescendants().OfType<WhoWasElected>().Single().BringIntoView();
        WikiPictures.Save(elections, "elections-who-was-elected");
        window.Close();
    }

    /// <summary>A federation: the form with its substates, a president by electors, a senate renewed by thirds.</summary>
    [AvaloniaFact]
    public void Pictures_of_a_federation()
    {
        MainWindow window = WikiPictures.OpenWorld();
        FederationWorld.Make(window.Session!.Editor);
        ElectionsWindow elections = Open(window);
        elections.Width = 1240;
        Press(elections, "Start:map");
        Choose(elections, "FromState", "Valmere");
        WikiPictures.Save(elections, "elections-from-federation");
        Press(elections, "FromCreate");
        Society society = elections.Desk.Society!;
        elections.Pages.SelectedIndex = 3;
        elections.Height = 940;
        Wait(elections);
        foreach ((string office, VotingSystem system) in new[] { ("President", VotingSystem.Electors), ("Senate", VotingSystem.RegionsFirst) })
        {
            OfficeElection election = society.Elections.First(one => one.Name == office);
            Press<RadioButton>(elections, "Election:" + election.Id);
            Wait(elections);
            Choose(elections, "System", system);
            Wait(elections);
            if (office == "Senate")
            {
                Choose(elections, "Sharing", "the same number each");
                Choose(elections, "Parts", "a third");
            }

            elections.Desk.ChangeLaw(election.Id, 0, "Change", law => law with { TermYears = office == "Senate" ? 2 : 4, SeatsForEach = 2, ElectorCount = 60 });
            Wait(elections);
            WikiPictures.Save(elections, "elections-" + office.ToLowerInvariant());
        }

        window.Close();
    }

    /// <summary>The historical models: the tree, Rome for a new country, the United States on eight substates.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_historical_models()
    {
        MainWindow window = WikiPictures.OpenWorld();
        FederationWorld.Make(window.Session!.Editor);
        ElectionsWindow elections = Open(window);
        elections.Width = 1240;
        elections.Height = 860;
        WikiPictures.Save(elections, "elections-start");
        Press(elections, "Start:models");
        Choose(elections, "ModelPlace", "Valmere (state of the map, new country)");
        WikiPictures.Save(elections, "models-tree");
        Select(elections, "Model:usa-today");
        WikiPictures.Save(elections, "models-federation");
        Press(elections, "UseModel");
        Wait(elections);
        WikiPictures.Save(elections, "models-used");
        elections.Pages.SelectedIndex = 0;
        WikiPictures.Save(elections, "models-used-people");
        elections.ShowModels();
        Wait(elections);
        Choose(elections, "ModelOrder", "How votes count");
        Select(elections, "Model:florence");
        WikiPictures.Save(elections, "models-reform");
        window.Close();
    }

    private static void Select(ElectionsWindow elections, string name)
    {
        TreeView tree = elections.Models!.Tree;
        tree.SelectedItem = tree.Items.OfType<TreeViewItem>().SelectMany(group => group.Items.OfType<TreeViewItem>()).First(item => item.Name == name);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>A country made from a state of the example world, and its results put on the map.</summary>
    [AvaloniaFact]
    public void Pictures_of_a_country_from_the_map()
    {
        MainWindow window = WikiPictures.OpenWorld();
        ElectionsWindow elections = Open(window);
        Press(elections, "Start:map");
        WikiPictures.Save(elections, "elections-from-map");
        Press(elections, "FromCreate");
        Wait(elections);
        elections.Pages.SelectedIndex = 2;
        WikiPictures.Save(elections, "elections-of-the-map");
        elections.Pages.SelectedIndex = 3;
        WikiPictures.Save(elections, "elections-offices");
        window.Session!.Editor.Execute(new PutSocietyCommand("Add country", ReadySocieties.Make(0, "Republic of Estval", 1900, 2000, 7) with { StateId = "st-estval" }));
        string made = elections.Desk.Society!.Id;
        elections.Desk.Open(window.Session!.Editor.Societies.Societies[^1].Id);
        Wait(elections);
        WikiPictures.Save(elections, "elections-no-office");
        elections.Desk.Open(made);
        Wait(elections);
        elections.Pages.SelectedIndex = 2;
        ResultsOnMapPanel panel = elections.Results.PutOnMap()!;
        Dispatcher.UIThread.RunJobs();
        WikiPictures.Save(elections, "elections-put");
        panel.Provinces.IsChecked = true;
        panel.Put();
        Dispatcher.UIThread.RunJobs();
        Society society = elections.Desk.Society!;
        window.ShowMapMode("at-" + society.Id + "-votes");
        window.Session!.Editor.ShowDate(window.Session!.Editor.Timed.Timeline.Dates[^1].Id);
        WikiPictures.Save(window, "elections-map");
        window.Close();
    }

    private static void Press(ElectionsWindow elections, string name)
    {
        Press<Button>(elections, name);
    }

    private static void Press<T>(ElectionsWindow elections, string name)
        where T : Button
    {
        T button = elections.GetVisualDescendants().OfType<T>().First(one => one.Name == name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Chooses an entry of a list of the window.</summary>
    /// <param name="elections">The window.</param>
    /// <param name="name">The name of the list.</param>
    /// <param name="entry">The entry.</param>
    internal static void Choose(ElectionsWindow elections, string name, object entry)
    {
        ComboBox box = elections.GetVisualDescendants().OfType<ComboBox>().First(one => one.Name == name);
        box.SelectedItem = entry;
        Assert.Equal(entry, box.SelectedItem);
        Dispatcher.UIThread.RunJobs();
        Wait(elections);
    }

    /// <summary>The same in the dark theme, to look at (not for the wiki).</summary>
    [AvaloniaFact]
    public void Picture_in_the_dark()
    {
        MainWindow window = WikiPictures.OpenWorld();
        try
        {
            Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;
            window.Session!.Editor.Execute(new PutSocietyCommand("Add country", ReadySocieties.Make(2, "Valmere", 1500, 1600, 7)));
            ElectionsWindow elections = Open(window);
            elections.Pages.SelectedIndex = 3;
            Wait(elections);
            WikiPictures.Save(elections, "elections-dark");
            elections.Pages.SelectedIndex = 2;
            WikiPictures.Save(elections, "elections-dark-parties");
        }
        finally
        {
            window.Close();
            Application.Current!.RequestedThemeVariant = UiThemes.CartographerVariant;
        }
    }

    internal static ElectionsWindow Open(MainWindow window)
    {
        window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
        Wait(elections);
        return elections;
    }

    // The simulation runs beside the app: wait until its result is shown.
    internal static void Wait(ElectionsWindow elections)
    {
        Dispatcher.UIThread.RunJobs();
        DateTime end = DateTime.UtcNow.AddSeconds(30);
        while (!elections.Desk.Running.IsCompleted && DateTime.UtcNow < end)
        {
            Thread.Sleep(5);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(elections.Desk.Running.IsCompletedSuccessfully);
        Dispatcher.UIThread.RunJobs();
    }
}
