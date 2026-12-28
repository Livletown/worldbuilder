// ElectionsWindowMapTests.cs (tests of subset 3.3 Interface)
//
// WHAT: the parts of the Elections window that touch the map: a country made from
// a state, an office made from an election, results put on the map, view mode.
// What exactly goes on the map is tested in Model.Tests (ElectionsOnMapTests).

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the Elections window and the map.</summary>
public sealed class ElectionsWindowMapTests
{
    /// <summary>From the cards: a state becomes a country with an office to elect, then elected people; Undo takes them back.</summary>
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

        string office = elections.Desk.Society!.Elections[0].OfficeId!;
        Assert.Equal(100, editor.Characters.FindFunction(office)!.Seats);

        int people = editor.Characters.Characters.Count;
        elections.Results.PutOnMap()!.Put();
        ElectionsWikiPictures.Wait(elections);
        Assert.True(editor.Characters.Characters.Count > people + 100);
        Assert.Equal(100, editor.Characters.HoldersAt(office, elections.Desk.History!.Elections[0].Outcomes[0].Year).Count);
        editor.Undo();
        Assert.Equal(people, editor.Characters.Characters.Count);
        editor.Undo();
        Assert.Null(editor.Characters.FindFunction(office));  // the new office came with the country, in one step
        Assert.Empty(editor.Societies.Societies);
        window.Close();
    }

    /// <summary>A country given to a state says which elections have no office, and makes them in one step; the office and the election then have one name.</summary>
    [AvaloniaFact]
    public void Elections_become_offices_of_the_state()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        elections.AddCountry(0);
        ComboBox state = elections.GetVisualDescendants().OfType<ComboBox>().First(one => one.Name == "StateBox");
        state.SelectedItem = "Estval";
        elections.Pages.SelectedIndex = 3;
        ElectionsWikiPictures.Wait(elections);
        Assert.Contains(elections.GetVisualDescendants().OfType<TextBlock>(), one => one.Text == "Parliament is not an office of Estval yet: nobody can hold it on the map.");
        Press(elections, "CreateOffices");
        ElectionsWikiPictures.Wait(elections);
        OfficeElection parliament = elections.Desk.Society!.Elections[0];
        Assert.All(elections.Desk.Society!.Elections, one => Assert.Equal("st-estval", editor.Characters.FindFunction(one.OfficeId)!.StateId));
        Assert.DoesNotContain(elections.GetVisualDescendants().OfType<Button>(), one => one.Name is "CreateOffice" or "CreateOffices");

        TextField name = elections.GetVisualDescendants().OfType<TextField>().First(one => one.Name == "ElectionName");
        name.Focus();
        name.Text = "Chamber of Estval";
        elections.KeyPressQwerty(Avalonia.Input.PhysicalKey.Enter, Avalonia.Input.RawInputModifiers.None);
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal("Chamber of Estval", editor.Characters.FindFunction(parliament.OfficeId)!.Name);
        Assert.Equal("Chamber of Estval", elections.Desk.History!.Society.Elections[0].Name);
        Assert.Contains(elections.GetVisualDescendants().OfType<RadioButton>(), one => one.Content is "Chamber of Estval");
        window.Close();
    }

    /// <summary>From the window Offices: the election of an office is added to the country of its state, then found again.</summary>
    [AvaloniaFact]
    public void An_office_opens_its_election()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        elections.ShowOffice("fn-council");
        Dispatcher.UIThread.RunJobs();
        CheckBox council = elections.GetVisualDescendants().OfType<CheckBox>().First(one => one.Name == "Elect:fn-council");
        Assert.True(council.IsChecked);
        Assert.False(elections.GetVisualDescendants().OfType<CheckBox>().First(one => one.Name == "Elect:fn-king").IsChecked);
        Press(elections, "FromCreate");
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(new[] { "fn-council" }, elections.Desk.Society!.Elections.Select(one => one.OfficeId));
        elections.ShowOffice("fn-king");
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(new[] { "fn-council", "fn-king" }, elections.Desk.Society!.Elections.Select(one => one.OfficeId));
        elections.ShowOffice("fn-king");
        ElectionsWikiPictures.Wait(elections);
        Assert.Equal(2, elections.Desk.Society!.Elections.Count);
        Assert.Equal("King of Valmere", elections.GetVisualDescendants().OfType<TextField>().First(one => one.Name == "ElectionName").Text);

        FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-valmere", "Valmere", "fn-council", _ => { });
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(offices.GetVisualDescendants().OfType<TextBlock>(), one => one.Text == "Elected every 5 years");
        window.Close();
    }

    /// <summary>Nothing ticked under "What they elect": the state gets no office.</summary>
    [AvaloniaFact]
    public void A_state_gets_no_office_that_was_not_wanted()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        Press(elections, "Start:map");
        foreach (CheckBox tick in elections.GetVisualDescendants().OfType<CheckBox>().Where(one => one.Name == "NewOffice" || (one.Name ?? "").StartsWith("Elect:", StringComparison.Ordinal)))
        {
            tick.IsChecked = false;
        }

        int before = window.Session!.Editor.Characters.Functions.Count;
        Press(elections, "FromCreate");
        Assert.NotNull(elections.Desk.Society);
        Assert.Equal(before, window.Session!.Editor.Characters.Functions.Count);
        window.Close();
    }

    /// <summary>An office fills one election only, and renaming it does not make every later change run the history again.</summary>
    [AvaloniaFact]
    public void An_office_goes_to_one_election_and_can_be_renamed()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-parl", "st-valmere", "Parliament") { Seats = 50 }));
        elections.AddCountry(0);
        ElectionsWikiPictures.Wait(elections);
        elections.Pages.SelectedIndex = 3;
        elections.Offices.Open(elections.Desk.Society!.Elections[1].Id);
        Dispatcher.UIThread.RunJobs();
        ComboBox box = elections.GetVisualDescendants().OfType<ComboBox>().First(one => one.Name == "Office");
        box.SelectedIndex = Enumerable.Range(0, box.ItemCount).First(i => box.Items[i]!.ToString()!.StartsWith("Parliament, 50", StringComparison.Ordinal));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(elections.Desk.Society!.Elections[1].Id, elections.Desk.Society.Elections.Single(one => one.OfficeId == "fn-parl").Id);

        editor.Execute(new ChangeFunctionCommand(editor.Characters.FindFunction("fn-parl")! with { Name = "Senate" }));
        ElectionsWikiPictures.Wait(elections);
        System.Threading.Tasks.Task run = elections.Desk.Running;
        editor.Execute(new PutSocietyCommand("Add country", ReadySocieties.Make(3, "Other", 1900, 2000, 7)));
        ElectionsWikiPictures.Wait(elections);
        Assert.Same(run, elections.Desk.Running);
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
        elections.GetVisualDescendants().OfType<TabControl>().First().SelectedIndex = 3;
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
