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
        Button button = elections.GetVisualDescendants().OfType<Button>().First(one => one.Name == name);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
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
