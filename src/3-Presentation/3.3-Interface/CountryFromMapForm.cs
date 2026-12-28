// CountryFromMapForm.cs (subset 3.3 Interface)
//
// WHAT: the form "From a state of the map" of the Elections window: which state,
// what tells its people apart (its cultures, religions, regions...), what counts
// them, and which of its offices they elect (CountryOfficesPart.cs). The country is then made by subset 1.20 (CountryFromMap.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Asks what to make a country from (see the file header).</summary>
internal sealed class CountryFromMapForm : UserControl
{
    private readonly ElectionDesk desk;
    private readonly List<PoliticalState> states;
    private readonly ComboBox stateBox = new ComboBox { Name = "FromState", MinWidth = 220, MinHeight = 28 };
    private readonly ComboBox peopleBox = new ComboBox { Name = "FromPeople", MinWidth = 220, MinHeight = 28 };
    private readonly StackPanel ticks = new StackPanel { Spacing = 2 };
    private readonly TextBlock provincesText = new TextBlock { FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap };
    private readonly Button create = new Button { Name = "FromCreate", Content = "Create the country" };
    private readonly CountryOfficesPart offices = new CountryOfficesPart();
    private readonly string? alsoElected;
    private readonly List<AttributeDefinition> numbers;
    private List<TraitSource> sources = new List<TraitSource>();

    /// <summary>Creates the form.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="states">The states of the map.</param>
    /// <param name="made">Called with the new country.</param>
    /// <param name="cancelled">Called when the user gives up.</param>
    /// <param name="officeId">An office to elect: its state is then chosen; null for the largest state.</param>
    public CountryFromMapForm(ElectionDesk desk, List<PoliticalState> states, Action<Society, bool> made, Action cancelled, string? officeId = null)
    {
        this.desk = desk;
        alsoElected = officeId;
        this.states = states;
        (numbers, int people) = UsualCountry.Numbers(desk.Editor.Attributes);
        stateBox.ItemsSource = states.ConvertAll(state => state.Name);
        List<string> counts = new List<string> { "every province the same" };
        counts.AddRange(numbers.ConvertAll(one => one.Name));
        peopleBox.ItemsSource = counts;
        peopleBox.SelectedIndex = 1 + people;
        stateBox.SelectionChanged += (sender, e) => ShowState();
        create.Click += (sender, e) => made(Make(), offices.ElectsSomething);
        Button cancel = new Button { Content = "Cancel" };
        cancel.Click += (sender, e) => cancelled();
        Content = new ScrollViewer { Content = MakeContent(cancel) };
        int ofOffice = states.FindIndex(state => state.Id == desk.Editor.Characters.FindFunction(officeId)?.StateId);
        stateBox.SelectedIndex = ofOffice >= 0 ? ofOffice : LargestState();
    }

    private StackPanel MakeContent(Button cancel)
    {
        StackPanel content = new StackPanel { Spacing = 8, MaxWidth = 620, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(new TextBlock { Text = "From a state of the map", Classes = { "title" } });
        content.Children.Add(new TextBlock { Text = "The people are read from its provinces, as they are at the date shown on the map. Everything can be changed afterwards.", TextWrapping = TextWrapping.Wrap });
        content.Children.Add(Row("State", stateBox));
        content.Children.Add(provincesText);
        content.Children.Add(InfoButton.Beside(new TextBlock { Text = "What makes its people different", Classes = { "heading" } },
            "Each tick becomes a trait of the people, with its shares worked out from the provinces. The largest peoples of the first one ticked get a party of their own, and the shares of the other traits are counted inside each of them.\n\nSubstates tell who lives in which state under this one: a president or a senate can then be elected substate by substate.\n\nAn age is always added, so that children do not vote."));
        content.Children.Add(ticks);
        content.Children.Add(InfoButton.Beside(Row("People counted by", peopleBox), "A number of the provinces that says how many people live there. Without one, every province counts for the same."));
        content.Children.Add(InfoButton.Beside(new TextBlock { Text = "What they elect", Classes = { "heading" } },
            "Each tick makes an election for that office of the state, with its name and its seats. The elected people can then hold it on the map.\n\nA new office is added to the state with the country."));
        content.Children.Add(offices);
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(create);
        buttons.Children.Add(cancel);
        content.Children.Add(buttons);
        return content;
    }

    private static StackPanel Row(string words, Control control)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        row.Children.Add(new TextBlock { Text = words, MinWidth = 120, VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(control);
        return row;
    }

    // The state with the most provinces: the most likely one.
    private int LargestState()
    {
        int largest = 0;
        int most = -1;
        for (int i = 0; i < states.Count; i++)
        {
            int provinces = StateOnMap.ProvincesOf(desk.Editor.Attributes, states[i].Id).Count;
            if (provinces > most)
            {
                most = provinces;
                largest = i;
            }
        }

        return largest;
    }

    // What can tell the people of the chosen state apart.
    private void ShowState()
    {
        ticks.Children.Clear();
        sources = new List<TraitSource>();
        if (stateBox.SelectedIndex < 0)
        {
            return;
        }

        AttributeBook book = desk.Editor.Attributes;
        offices.Show(desk.Editor.Characters, states[stateBox.SelectedIndex].Id, alsoElected);
        List<string> provinces = StateOnMap.ProvincesOf(book, states[stateBox.SelectedIndex].Id);
        (sources, int ticked) = UsualCountry.Sources(book, states[stateBox.SelectedIndex].Id);
        foreach (TraitSource source in sources)
        {
            ticks.Children.Add(new CheckBox { Content = source.Name, IsChecked = ticks.Children.Count < ticked });
        }

        if (sources.Count == 0)
        {
            ticks.Children.Add(new TextBlock { Text = "Its provinces are all alike: nothing on the map tells its people apart. You can add traits afterwards.", TextWrapping = TextWrapping.Wrap });
        }

        provincesText.Text = provinces.Count == 0 ? "It has no province at the date shown on the map." : provinces.Count + (provinces.Count == 1 ? " province" : " provinces") + " at the date shown on the map";
        create.IsEnabled = provinces.Count > 0;
    }

    private Society Make()
    {
        PoliticalState state = states[stateBox.SelectedIndex];
        List<TraitSource> chosen = new List<TraitSource>();
        for (int i = 0; i < sources.Count; i++)
        {
            if (ticks.Children[i] is CheckBox { IsChecked: true })
            {
                chosen.Add(sources[i]);
            }
        }

        string? peopleId = peopleBox.SelectedIndex <= 0 ? null : numbers[peopleBox.SelectedIndex - 1].Id;
        double start = UsualCountry.Start(desk.Editor);
        CountryChoice choice = new CountryChoice(state.Id, state.Name, chosen, peopleId, start, start + UsualCountry.Years, Random.Shared.Next(1, int.MaxValue));
        return CountryFromMap.Make(desk.Editor.Attributes, desk.Editor.Characters, offices.In(choice));
    }
}
