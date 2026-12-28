// HistoricalModelsForm.cs (subset 3.3 Interface)
//
// WHAT: the page "Historical models" of the Elections window: on the left, a tree of
// elections taken from history (subset 1.25); on the right, the one chosen and how it
// fits the country (HistoricalModelCard.cs). At the top, which country it is for.
//
// WHY A TREE WITH ONE QUESTION PER LEVEL (the project owner's request): first when (or
// where, or who votes, or how votes count: the user says which), then which country,
// then which of its offices. A list of forty names would have to be read whole.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HistoricalElections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>For whom a model is used.</summary>
/// <param name="Words">What is written in the list.</param>
/// <param name="Name">The name of the country or of the state.</param>
/// <param name="SocietyId">The country that gets it, or null for a new one.</param>
/// <param name="State">The state of a new country, or null for one that is not on the map.</param>
internal sealed record ModelPlace(string Words, string Name, string? SocietyId, PoliticalState? State);

/// <summary>Chooses a historical model (see the file header).</summary>
internal sealed class HistoricalModelsForm : UserControl
{
    private static readonly string[] OrderNames = { "Time", "Place", "Who votes", "How votes count" };

    private readonly ElectionDesk desk;
    private readonly List<PoliticalState> states;
    private readonly TreeView tree = new TreeView { Name = "ModelTree", SelectionMode = SelectionMode.Single };
    private readonly TextBox searchBox = new TextBox { Name = "ModelSearch", PlaceholderText = "Search: Rome, lot, women...", MinHeight = 28 };
    private readonly ComboBox orderBox = new ComboBox { Name = "ModelOrder", ItemsSource = OrderNames, SelectedIndex = 0, MinHeight = 28, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox placeBox = new ComboBox { Name = "ModelPlace", MinHeight = 28, MinWidth = 260 };
    private readonly HistoricalModelCard card;
    private List<ModelPlace> places = new List<ModelPlace>();
    private object? madeFrom;
    private bool filling;

    /// <summary>Creates the form.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    /// <param name="states">The states of the map.</param>
    /// <param name="made">Called with the country changed or made, and the IDs of the elections it got.</param>
    /// <param name="cancelled">Called when the user gives up.</param>
    public HistoricalModelsForm(ElectionDesk desk, List<PoliticalState> states, Action<Society, List<string>> made, Action cancelled)
    {
        this.desk = desk;
        this.states = states;
        card = new HistoricalModelCard(desk, made);
        searchBox.TextChanged += (sender, e) => FillTree();
        orderBox.SelectionChanged += (sender, e) => FillTree();
        tree.SelectionChanged += (sender, e) => ShowSelected();
        placeBox.SelectionChanged += (sender, e) => ShowSelected();
        Button cancel = new Button { Content = "Close the models", VerticalAlignment = VerticalAlignment.Center };
        cancel.Click += (sender, e) => cancelled();
        Content = MakeContent(cancel);
        FollowMap();
        FillTree();
    }

    /// <summary>The card on the right (for tests).</summary>
    internal HistoricalModelCard Card
    {
        get { return card; }
    }

    /// <summary>The tree (for tests).</summary>
    internal TreeView Tree
    {
        get { return tree; }
    }

    /// <summary>Follows a change of the map: countries, states and offices may be others now.</summary>
    internal void FollowMap()
    {
        object now = (desk.Editor.Societies, desk.Editor.Attributes, desk.Editor.Characters);
        if (now.Equals(madeFrom))
        {
            return;
        }

        madeFrom = now;
        ModelPlace? before = placeBox.SelectedIndex < 0 ? null : places[placeBox.SelectedIndex];
        places = Places();
        int same = places.FindIndex(place => before != null && place.SocietyId == before.SocietyId && place.State?.Id == before.State?.Id);
        filling = true;
        placeBox.ItemsSource = places.ConvertAll(place => place.Words);
        placeBox.SelectedIndex = Math.Max(0, same);
        filling = false;
        ShowSelected(same >= 0);
    }

    // The country open comes first, then the others, then the states that have none (the largest first), then a new one.
    private List<ModelPlace> Places()
    {
        List<ModelPlace> all = new List<ModelPlace>();
        HashSet<string> withCountry = new HashSet<string>(StringComparer.Ordinal);
        foreach (Society society in desk.Editor.Societies.Societies)
        {
            withCountry.Add(society.StateId ?? "");
            ModelPlace place = new ModelPlace(society.Name, society.Name, society.Id, null);
            all.Insert(society.Id == desk.Society?.Id ? 0 : all.Count, place);
        }

        List<(PoliticalState State, int Provinces)> free = new List<(PoliticalState State, int Provinces)>();
        foreach (PoliticalState state in states)
        {
            int provinces = withCountry.Contains(state.Id) ? 0 : StateOnMap.ProvincesOf(desk.Editor.Attributes, state.Id).Count;
            if (provinces > 0)
            {
                free.Add((state, provinces));
            }
        }

        free.Sort((one, other) => one.Provinces != other.Provinces ? other.Provinces.CompareTo(one.Provinces) : string.CompareOrdinal(one.State.Name, other.State.Name));
        all.AddRange(free.ConvertAll(one => new ModelPlace(one.State.Name + " (state of the map, new country)", one.State.Name, null, one.State)));
        all.Add(new ModelPlace("A new country, not on the map", "", null, null));
        return all;
    }

    private Grid MakeContent(Button cancel)
    {
        WrapPanel top = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8), ItemSpacing = 10 };
        top.Children.Add(new TextBlock { Text = "Historical models", Classes = { "title" }, VerticalAlignment = VerticalAlignment.Center });
        top.Children.Add(new InfoButton("Elections as they were held once. Choose one in the tree, then for whom: a country you have, a state of the map, or a new country.\n\n"
            + "A model only adds: your people, your parties and your other elections stay. Where your country has what the model needs (substates, religions, ages, an office), the model takes yours.\n\n"
            + "The rules follow history; the shares of the people and who likes which party are rough estimates."));
        top.Children.Add(new TextBlock { Text = "for", VerticalAlignment = VerticalAlignment.Center });
        top.Children.Add(placeBox);
        top.Children.Add(cancel);

        StackPanel finding = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 6) };
        finding.Children.Add(searchBox);
        Grid order = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,8,*") };
        order.Children.Add(new TextBlock { Text = "Sort by", VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(orderBox, 2);
        order.Children.Add(orderBox);
        finding.Children.Add(order);
        DockPanel left = new DockPanel();
        DockPanel.SetDock(finding, Dock.Top);
        left.Children.Add(finding);
        left.Children.Add(tree);

        Grid content = new Grid { ColumnDefinitions = new ColumnDefinitions("340,16,*"), RowDefinitions = new RowDefinitions("Auto,*") };
        Grid.SetColumnSpan(top, 3);
        Grid.SetRow(left, 1);
        Grid.SetRow(card, 1);
        Grid.SetColumn(card, 2);
        content.Children.Add(top);
        content.Children.Add(left);
        content.Children.Add(card);
        return content;
    }

    // Three levels: the group, the country and its years, its offices.
    private void FillTree()
    {
        string? chosen = card.Model?.Id;
        filling = true;
        tree.Items.Clear();
        TreeViewItem? toSelect = null;
        TreeViewItem? first = null;
        foreach (ModelGroup group in ModelTree.By((ModelOrder)Math.Max(0, orderBox.SelectedIndex), searchBox.Text ?? ""))
        {
            TreeViewItem groupItem = new TreeViewItem { Header = new TextBlock { Text = group.Name, FontWeight = FontWeight.SemiBold }, IsExpanded = true };
            foreach (ModelEntry entry in group.Entries)
            {
                TreeViewItem item = new TreeViewItem { Name = "Model:" + entry.Model.Id, Header = NameAndYears(entry.Model), Tag = entry };
                foreach (ModelOffice office in entry.Offices)
                {
                    item.Items.Add(new TreeViewItem { Header = office.Name, Tag = new ModelEntry(entry.Model, new[] { office }) });
                }

                groupItem.Items.Add(item);
                first ??= item;
                toSelect = toSelect == null && entry.Model.Id == chosen ? item : toSelect;
            }

            tree.Items.Add(groupItem);
        }

        if (tree.Items.Count == 0)
        {
            tree.Items.Add(new TreeViewItem { Header = "No model has these words", IsEnabled = false });
        }

        tree.SelectedItem = toSelect ?? first;
        filling = false;
        if (toSelect == null)
        {
            ShowSelected();
        }
    }

    private static Control NameAndYears(HistoricalModel model)
    {
        TextBlock text = new TextBlock();
        text.Inlines!.Add(new Avalonia.Controls.Documents.Run(model.Name));
        text.Inlines.Add(new Avalonia.Controls.Documents.Run("   " + model.Years) { FontSize = 11 });
        return text;
    }

    private void ShowSelected(bool keep = false)
    {
        if (filling || placeBox.SelectedIndex < 0 || tree.SelectedItem is not TreeViewItem { Tag: ModelEntry entry })
        {
            return;
        }

        card.Show(entry, places[placeBox.SelectedIndex], keep);
    }
}
