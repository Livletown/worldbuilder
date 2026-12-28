// HistoricalModelsWindowTests.cs (tests of subset 3.3 Interface)
//
// WHAT: the historical models in the Elections window: choosing one in the tree, how it
// fits a state and a country that exist, one undo step; and elections by substates
// chosen by hand. What a model does to a country is tested in Model.Tests.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the historical models in the window (see the file header).</summary>
public sealed class HistoricalModelsWindowTests
{
    private const string NewInValmere = "Valmere (state of the map, new country)";

    /// <summary>The Senate of the United States for a state with eight substates: its own office, two seats each, and one undo step.</summary>
    [AvaloniaFact]
    public void A_model_makes_a_country_of_a_state()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        int offices = editor.Characters.Functions.Count;
        Press(elections, "Start:models");
        ElectionsWikiPictures.Choose(elections, "ModelPlace", NewInValmere);
        Select(elections, "Model:venice");
        Tick(elections, "ModelOffice:Senate", false);
        Choose(elections, "Becomes:Doge", "a new office");
        Assert.Contains("Order is Nobles", LawOf(elections, "Doge"), StringComparison.Ordinal);
        Choose(elections, "Fit:Estate", "do without");
        Assert.DoesNotContain("Order", LawOf(elections, "Doge"), StringComparison.Ordinal);
        Press(elections, "UseModel");
        ElectionsWikiPictures.Wait(elections);

        Society society = Assert.Single(editor.Societies.Societies);
        Assert.Equal("st-valmere", society.StateId);
        OfficeElection doge = Assert.Single(society.Elections);
        Assert.Equal("Doge", editor.Characters.FindFunction(doge.OfficeId)!.Name);
        Assert.Equal(offices + 1, editor.Characters.Functions.Count);
        Assert.NotNull(elections.Desk.History);
        Assert.Null(elections.Models);
        editor.Undo();
        Assert.Equal(offices, editor.Characters.Functions.Count);
        Assert.Empty(editor.Societies.Societies);
        window.Close();
    }

    /// <summary>A country that exists keeps everything; its own election gets a new law from a year on.</summary>
    [AvaloniaFact]
    public void A_model_reforms_an_election_of_a_country()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        Society before = ReadySocieties.Make(0, "Estval", 1900, 2000, 7) with { StateId = "st-estval" };
        editor.Execute(new PutSocietyCommand("Add country", before));
        ElectionsWikiPictures.Wait(elections);  // the window opens the new country
        elections.ShowModels();
        ElectionsWikiPictures.Wait(elections);
        Select(elections, "Model:germany-today");
        Assert.False(Find<NumberField>(elections, "ModelFrom").IsEffectivelyVisible);
        Choose(elections, "Becomes:Bundestag", "Parliament (its law changes)");
        NumberField year = Find<NumberField>(elections, "ModelFrom");
        Assert.True(year.IsEffectivelyVisible);
        year.Text = "1949";
        year.RaiseEvent(new Avalonia.Input.KeyEventArgs { RoutedEvent = Avalonia.Input.InputElement.KeyDownEvent, Key = Avalonia.Input.Key.Enter });
        Dispatcher.UIThread.RunJobs();
        Press(elections, "UseModel");
        ElectionsWikiPictures.Wait(elections);
        Society after = Assert.Single(editor.Societies.Societies);
        Assert.Equal(before.Parties.Select(party => party.Id), after.Parties.Select(party => party.Id));
        Assert.Equal(new double?[] { null, 1949 }, after.Elections[0].Laws.Select(law => law.From));
        Assert.Equal(before.Elections[1], after.Elections[1]);
        Assert.Null(after.Elections[0].OfficeId);  // no office is made for it: the office would give its seats to the years before too
        Assert.Equal(before.Elections[0].Laws[0].Seats, after.Elections[0].Laws[0].Seats);
        editor.Undo();
        Assert.Single(editor.Societies.Societies[0].Elections[0].Laws);
        window.Close();
    }

    /// <summary>Nothing ticked: nothing to do. Two offices never become the same one. The tree is found by words, and follows the map.</summary>
    [AvaloniaFact]
    public void The_choices_hold_together()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        Press(elections, "Start:models");
        ElectionsWikiPictures.Choose(elections, "ModelPlace", NewInValmere);
        Find<TextBox>(elections, "ModelSearch").Text = "lot tribe";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("athens", elections.Models!.Card.Model!.Id);
        Choose(elections, "Becomes:Council of 500", "Senate, 16 seats (your office)");
        Choose(elections, "Becomes:Generals", "Senate, 16 seats (your office)");
        Assert.Equal("a new office", Find<ComboBox>(elections, "Becomes:Council of 500").SelectedItem);
        Assert.StartsWith("16 seats", LawOf(elections, "Generals"), StringComparison.Ordinal);
        Tick(elections, "ModelOffice:Council of 500", false);
        Tick(elections, "ModelOffice:Generals", false);
        Assert.False(Find<Button>(elections, "UseModel").IsEnabled);
        Find<TextBox>(elections, "ModelSearch").Text = "zzz";
        Dispatcher.UIThread.RunJobs();
        Assert.Single(elections.Models!.Tree.Items);

        // The state loses its office while the form is open: it is no longer proposed.
        Find<TextBox>(elections, "ModelSearch").Text = "athens";
        window.Session!.Editor.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain("Senate, 16 seats (your office)", Find<ComboBox>(elections, "Becomes:Generals").Items);
        window.Close();
    }

    /// <summary>One office first, then the others: the substates come with the office that needs them, and a change of the map takes nothing back.</summary>
    [AvaloniaFact]
    public void Offices_ticked_later_get_what_they_need()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        Press(elections, "Start:models");
        ElectionsWikiPictures.Choose(elections, "ModelPlace", NewInValmere);
        TreeView tree = elections.Models!.Tree;
        TreeViewItem country = tree.Items.OfType<TreeViewItem>().SelectMany(group => group.Items.OfType<TreeViewItem>()).First(item => item.Name == "Model:usa-today");
        tree.SelectedItem = country.Items.OfType<TreeViewItem>().Single(item => item.Header as string == "House of Representatives");
        Dispatcher.UIThread.RunJobs();
        Assert.Contains("your office", (string)Find<ComboBox>(elections, "Becomes:House of Representatives").SelectedItem!, StringComparison.Ordinal);
        Tick(elections, "ModelOffice:President", true);
        Assert.StartsWith("1 seat, electors", LawOf(elections, "President"), StringComparison.Ordinal);
        Assert.Contains("Substates: ", LawOf(elections, "President"), StringComparison.Ordinal);

        Choose(elections, "Fit:Origin", "do without");
        MapEditor editor = window.Session!.Editor;
        editor.Execute(new PutSocietyCommand("Add country", ReadySocieties.Make(0, "Elsewhere", 1900, 1950, 7)));
        editor.Undo();
        elections.Models!.FollowMap();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("do without", Find<ComboBox>(elections, "Fit:Origin").SelectedItem);
        Assert.True(Find<CheckBox>(elections, "ModelOffice:President").IsChecked);
        Assert.False(Find<CheckBox>(elections, "ModelOffice:Senate").IsChecked);
        window.Close();
    }

    /// <summary>By hand: the system "Electors" takes the substates of the map in the same undo step; the page People offers them too.</summary>
    [AvaloniaFact]
    public void Substates_are_offered_to_a_country_that_exists()
    {
        (MainWindow window, ElectionsWindow elections) = Open();
        MapEditor editor = window.Session!.Editor;
        Society before = ReadySocieties.Make(0, "Valmere", 1900, 1950, 7) with { StateId = "st-valmere" };
        editor.Execute(new PutSocietyCommand("Add country", before));
        elections.Pages.SelectedIndex = 3;
        ElectionsWikiPictures.Wait(elections);
        elections.Offices.Open(before.Elections[1].Id);
        ElectionsWikiPictures.Wait(elections);
        ElectionsWikiPictures.Choose(elections, "System", VotingSystem.Electors);
        Society after = elections.Desk.Society!;
        Trait substates = Substates.TraitIn(editor.Attributes, after)!;
        Assert.Equal(8, substates.Values.Count);
        Assert.Equal(substates.Id, after.Elections[1].Laws[0].SeatsByTrait);
        Assert.Equal(before.Traits, after.Traits.Take(before.Traits.Count));
        editor.Undo();
        Assert.Equal(before.Traits.Count, editor.Societies.Societies[0].Traits.Count);
        Assert.Contains(MapTraits.Free(editor.Attributes, editor.Societies.Societies[0]), source => source.UnderStateId == "st-valmere");
        window.Close();
    }

    private static (MainWindow Window, ElectionsWindow Elections) Open()
    {
        MainWindow window = WikiPictures.OpenWorld();
        FederationWorld.Make(window.Session!.Editor);
        return (window, ElectionsWikiPictures.Open(window));
    }

    private static T Find<T>(ElectionsWindow elections, string name)
        where T : Control
    {
        return elections.GetVisualDescendants().OfType<T>().First(one => one.Name == name);
    }

    private static void Press(ElectionsWindow elections, string name)
    {
        Find<Button>(elections, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Tick(ElectionsWindow elections, string name, bool on)
    {
        Find<CheckBox>(elections, name).IsChecked = on;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Choose(ElectionsWindow elections, string name, string entry)
    {
        ComboBox box = Find<ComboBox>(elections, name);
        Assert.Contains(entry, box.Items.Select(item => item as string));
        box.SelectedItem = entry;
        Dispatcher.UIThread.RunJobs();
    }

    private static void Select(ElectionsWindow elections, string name)
    {
        TreeView tree = elections.Models!.Tree;
        tree.SelectedItem = tree.Items.OfType<TreeViewItem>().SelectMany(group => group.Items.OfType<TreeViewItem>()).First(item => item.Name == name);
        Dispatcher.UIThread.RunJobs();
    }

    // The words under an office of the model.
    private static string LawOf(ElectionsWindow elections, string office)
    {
        return elections.Models!.Card.LawWordsOf(office);
    }
}
