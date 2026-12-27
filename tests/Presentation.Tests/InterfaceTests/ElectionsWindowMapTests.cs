// ElectionsWindowMapTests.cs (tests of subset 3.3 Interface)
//
// WHAT: the parts of the Elections window that touch the map: a country made from
// a state, an office made from an election, results put on the map, view mode.
// What exactly goes on the map is tested in Model.Tests (ElectionsOnMapTests).

using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the Elections window and the map.</summary>
public sealed class ElectionsWindowMapTests
{
    /// <summary>From the cards: a state becomes a country; its election gets an office, then elected people; Undo takes them back.</summary>
    [AvaloniaFact]
    public void From_the_map_and_back()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        Press(elections, "Start:map");
        Assert.Empty(editor.Societies.Societies);
        Press(elections, "FromCreate");
        ElectionsWikiPictures.Wait(elections);
        Society society = elections.Desk.Society!;
        Assert.NotNull(society.StateId);
        Assert.Contains(society.Traits, trait => trait.AttributeId == "at-culture");

        elections.Pages.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        Press(elections, "CreateOffice");
        ElectionsWikiPictures.Wait(elections);
        string office = elections.Desk.Society!.Elections[0].OfficeId!;
        Assert.Equal(100, editor.Characters.FindFunction(office)!.Seats);

        int people = editor.Characters.Characters.Count;
        elections.Results.PutOnMap()!.Put();
        ElectionsWikiPictures.Wait(elections);
        Assert.True(editor.Characters.Characters.Count > people + 100);
        Assert.Equal(100, editor.Characters.HoldersAt(office, elections.Desk.History!.Elections[0].Outcomes[0].Year).Count);
        editor.Undo();
        Assert.Equal(people, editor.Characters.Characters.Count);
        window.Close();
    }

    /// <summary>Cancel in the form brings the cards back.</summary>
    [AvaloniaFact]
    public void The_form_can_be_cancelled()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        Press(elections, "Start:map");
        Button cancel = elections.GetVisualDescendants().OfType<Button>().First(one => one.Content as string == "Cancel");
        cancel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(elections.GetVisualDescendants().OfType<Button>(), one => one.Name == "Start:0" && one.IsEffectivelyVisible);
        window.Close();
    }

    /// <summary>In view mode, nothing of the map changes.</summary>
    [AvaloniaFact]
    public void View_mode_changes_nothing()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.AddCountry(3);
        ElectionsWikiPictures.Wait(elections);
        MapEditor editor = window.Session!.Editor;
        SocietyBook before = editor.Societies;
        editor.SetViewMode(true);
        elections.Desk.Change("Rename country", now => now with { Name = "Other" });
        elections.Results.PutOnMap()!.Put();
        Assert.Same(before, editor.Societies);
        Assert.DoesNotContain(editor.TimelineBook.Events, one => one.Title.Contains("elected"));
        window.Close();
    }

    /// <summary>Many clicks on "+ Reform": every reform has a year of its own.</summary>
    [AvaloniaFact]
    public void Reforms_never_share_a_year()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.AddCountry(3);
        ElectionsWikiPictures.Wait(elections);
        elections.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        for (int i = 0; i < 12; i++)
        {
            Button reform = elections.GetVisualDescendants().OfType<Button>().First(one => one.Content is "+ Reform");
            reform.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
        }

        double?[] years = elections.Desk.Society!.Elections[0].Laws.Select(law => law.From).ToArray();
        Assert.Equal(13, years.Length);
        Assert.Equal(years.Length, years.Distinct().Count());
        Assert.Equal(years.Skip(1).Order(), years.Skip(1));
        window.Close();
    }

    private static (MainWindow Window, ElectionsWindow Elections) Open()
    {
        MainWindow window = WikiPictures.OpenWorld();
        window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
        ElectionsWikiPictures.Wait(elections);
        return (window, elections);
    }

    private static void Press(ElectionsWindow elections, string name)
    {
        Button button = elections.GetVisualDescendants().OfType<Button>().First(one => one.Name == name);
        Assert.True(button.IsEffectivelyEnabled);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
