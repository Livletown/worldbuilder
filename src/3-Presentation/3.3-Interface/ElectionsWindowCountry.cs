// ElectionsWindowCountry.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsWindow class ("partial class"): the bar at
// the top (the country open, its state on the map, the button that rolls the
// dice again, and the menu to rename, copy or remove it), and the cards to begin
// with when there is no country yet.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The country of the Elections window (see the file header).</summary>
public sealed partial class ElectionsWindow
{
    private static readonly string[] ReadyExplanations =
    {
        "Four parties, a parliament and a president elected by all adults, polls every year.",
        "At first only rich men vote. Two reforms open the vote to all men, then to women, and a workers' party is born.",
        "Nobles, clergy and commoners each send the same number of deputies. No polls.",
        "Two parties and one election, to build your own country piece by piece.",
    };

    private readonly ComboBox countryBox = new ComboBox { Name = "CountryBox", MinWidth = 170, MinHeight = 28, VerticalAlignment = VerticalAlignment.Center };
    private readonly ComboBox stateBox = new ComboBox { Name = "StateBox", MinWidth = 120, MaxWidth = 220, MinHeight = 28, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel countryTools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
    private List<PoliticalState> states = new List<PoliticalState>();
    private bool fillingCountries;
    private bool asking;  // the form "From a state of the map", or the historical models, are shown

    private Control MakeCountryBar()
    {
        countryBox.SelectionChanged += (sender, e) =>
        {
            if (!fillingCountries && countryBox.SelectedIndex >= 0)
            {
                desk.Open(desk.Editor.Societies.Societies[countryBox.SelectedIndex].Id);
            }
        };
        stateBox.SelectionChanged += (sender, e) =>
        {
            if (!fillingCountries)
            {
                string? stateId = stateBox.SelectedIndex <= 0 ? null : states[stateBox.SelectedIndex - 1].Id;
                desk.Change("Link country to a state", now => LinkedOffices.InState(now, desk.Editor.Characters, stateId));
            }
        };
        Button roll = new Button { Name = "RollButton", Content = RollWords() };
        ToolTip.SetTip(roll, "Same country, other luck: another history");
        roll.Click += (sender, e) => desk.Change("Roll again", now => now with { Seed = Random.Shared.Next(1, int.MaxValue), Rules = Society.RulesNow });

        countryTools.Children.Add(new TextBlock { Text = "State on the map", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) });
        countryTools.Children.Add(stateBox);
        countryTools.Children.Add(roll);
        countryTools.Children.Add(new InfoButton("The same settings always give the same history, down to the last vote: your map keeps the settings, not the results. Roll again changes the luck, and only the luck. Ctrl+Z brings the history before back."));

        StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 10) };
        bar.Children.Add(countryBox);
        bar.Children.Add(MakeCountryMenu());
        bar.Children.Add(countryTools);
        return bar;
    }

    private static StackPanel RollWords()
    {
        StackPanel words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        words.Children.Add(UiIcon.Small("Dice", 16));
        words.Children.Add(new TextBlock { Text = "Roll again" });
        return words;
    }

    private Button MakeCountryMenu()
    {
        MenuFlyout menu = new MenuFlyout();
        menu.Opening += (sender, e) =>
        {
            menu.Items.Clear();
            MenuItem add = new MenuItem { Header = "New country" };
            for (int i = 0; i < ReadySocieties.Names.Count; i++)
            {
                int which = i;  // each entry needs its own number
                add.Items.Add(Entry(ReadySocieties.Names[i], () => AddCountry(which)));
            }

            MenuItem fromMap = Entry("From a state of the map...", () => AskState(null));
            fromMap.IsEnabled = states.Count > 0;
            add.Items.Add(fromMap);
            menu.Items.Add(add);
            menu.Items.Add(Entry("Historical models...", ShowModels));
            if (desk.Society != null)
            {
                menu.Items.Add(Entry("Copy this country", CopyCountry));
                menu.Items.Add(Entry("Rename...", RenameCountry));
                menu.Items.Add(Entry("Remove", RemoveCountry));
            }
        };
        return new Button { Name = "CountryMenu", Content = UiIcon.WordsWithArrow("Country"), Flyout = menu };
    }

    private static MenuItem Entry(string words, Action click)
    {
        MenuItem entry = new MenuItem { Header = words };
        entry.Click += (sender, e) => click();
        return entry;
    }

    // Fills the bar from the map.
    private void ShowCountries()
    {
        fillingCountries = true;
        List<Society> all = new List<Society>(desk.Editor.Societies.Societies);
        countryBox.IsVisible = all.Count > 0;
        countryBox.ItemsSource = all.ConvertAll(one => one.Name);
        countryBox.SelectedIndex = all.FindIndex(one => one.Id == desk.Society?.Id);
        countryTools.IsVisible = desk.Society != null;

        states = new List<PoliticalState>();
        foreach (AttributeDefinition attribute in desk.Editor.Attributes.Attributes)
        {
            states.AddRange(attribute.States);
        }

        List<string> names = new List<string> { states.Count == 0 ? "no state yet" : "none" };
        names.AddRange(states.ConvertAll(state => state.Name));
        stateBox.ItemsSource = names;
        stateBox.SelectedIndex = 1 + states.FindIndex(state => state.Id == desk.Society?.StateId);
        stateBox.IsEnabled = states.Count > 0;
        fillingCountries = false;
    }

    /// <summary>Adds a ready-made country and opens it.</summary>
    /// <param name="which">Its place in <see cref="ReadySocieties.Names"/>.</param>
    internal void AddCountry(int which)
    {
        List<string> taken = new List<Society>(desk.Editor.Societies.Societies).ConvertAll(one => one.Name);
        Society made = ReadySocieties.Make(which, ElectionsPeople.FreeName("New country", taken), 1900, 2000, Random.Shared.Next(1, int.MaxValue));
        Put("Add country", made);
    }

    private void Put(string name, Society society, bool withOffices = false)
    {
        // The offices of its elections are made with it, in one undo step.
        List<string> missing = LinkedOffices.WithoutOffice(society, desk.Editor.Characters).ConvertAll(one => one.Id);
        CommandResult result = society.StateId == null || !withOffices ? desk.Editor.Execute(new PutSocietyCommand(name, society))
            : desk.Editor.Execute(new CreateOfficesCommand(name, society, missing));
        desk.Say(result.WasDone ? name + ": " + society.Name + "." : result.RefusalReason ?? "");
        if (result.WasDone)
        {
            desk.Open(society.Id);
        }
    }

    // A copy with a new ID: what is inside keeps its own, they are only read inside one country.
    private void CopyCountry()
    {
        if (desk.Society is Society society)
        {
            List<string> taken = new List<Society>(desk.Editor.Societies.Societies).ConvertAll(one => one.Name);
            Put("Copy country", SocietyEditing.Copy(society, ElectionsPeople.FreeName(society.Name, taken)));
        }
    }

    // The name is typed in a small box over the menu's button.
    private void RenameCountry()
    {
        if (desk.Society is not Society society)
        {
            return;
        }

        Flyout bubble = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        TextField box = new TextField("CountryName", society.Name, text =>
        {
            bubble.Hide();
            desk.Change("Rename country", now => now with { Name = text });
        })
        { Width = 220 };
        bubble.Content = box;
        bubble.ShowAt(countryBox);
        box.Focus();
        box.SelectAll();
    }

    private void RemoveCountry()
    {
        if (desk.Society is Society society)
        {
            desk.Editor.Execute(new RemoveSocietyCommand(society.Id));
            desk.Say("Removed " + society.Name + ". Ctrl+Z brings it back.");
        }
    }

    // Shows the form that makes a country from a state, in place of the rest; the office is one to elect, or null.
    private void AskState(string? officeId)
    {
        CountryFromMapForm form = new CountryFromMapForm(desk, states, (made, withOffices) =>
        {
            asking = false;
            List<string> taken = new List<Society>(desk.Editor.Societies.Societies).ConvertAll(one => one.Name);
            Put("Add country", made with { Name = ElectionsPeople.FreeName(made.Name, taken) }, withOffices);
        }, () =>
        {
            asking = false;
            ShowCountry();
        }, officeId);
        models = null;
        asking = true;
        start.Content = form;
        start.IsVisible = true;
        work.IsVisible = false;
    }

    private static Button Card(string name, string title, string explanation, Action click)
    {
        StackPanel words = new StackPanel { Spacing = 2 };
        words.Children.Add(new TextBlock { Text = title, Classes = { "name" } });
        words.Children.Add(new TextBlock { Text = explanation, TextWrapping = TextWrapping.Wrap });
        Button card = new Button { Name = name, Content = words, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(14, 10) };
        card.Click += (sender, e) => click();
        return card;
    }

    // What is shown when there is no country: one card for each ready-made one.
    private Control StartChoices()
    {
        StackPanel cards = new StackPanel { Spacing = 10, MaxWidth = 620, VerticalAlignment = VerticalAlignment.Center };
        cards.Children.Add(new TextBlock { Text = "Which country do you begin with?", Classes = { "title" } });
        cards.Children.Add(new TextBlock { Text = "Each one runs at once. Everything in it can be changed: its people, its parties, its laws.", TextWrapping = TextWrapping.Wrap });
        for (int i = 0; i < ReadySocieties.Names.Count; i++)
        {
            int which = i;  // each card needs its own number
            cards.Children.Add(Card("Start:" + i, ReadySocieties.Names[i], ReadyExplanations[i], () => AddCountry(which)));
        }

        if (states.Count > 0)
        {
            cards.Children.Add(Card("Start:map", "From a state of the map", "Its cultures, religions and regions become its people, as the provinces have them, and its offices are what they elect.", () => AskState(null)));
        }

        cards.Children.Add(Card("Start:models", "A historical model", ModelsExplanation, ShowModels));
        return cards;
    }
}
