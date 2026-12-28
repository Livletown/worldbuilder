// HouseRow.cs (subset 3.3 Interface)
//
// WHAT: the boxes of one house in "Generate people > Houses":
//   [name                    ]                    [×]
//   Founded in   [1020]  until [goes on]
//   Comes from   [House Alding v] and [Nobody v]
//   People       [Heads and their children v]
//   why it cannot be made
// A dynasty of the map is one line only: others can come from it or marry into it.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A house offered in a list.</summary>
/// <param name="Key">Its key in the plan, or null for "nobody".</param>
/// <param name="Words">Its name.</param>
internal sealed record HouseChoice(string? Key, string Words)
{
    /// <inheritdoc />
    public override string ToString()
    {
        return Words;
    }
}

/// <summary>The boxes of one house (see the file header).</summary>
internal sealed class HouseRow : Border
{
    private static readonly string[] FullnessWords = { "Heads, husbands and wives", "Heads and their children", "Everyone" };

    private readonly TextBox nameBox = new TextBox { PlaceholderText = "Name", Width = 220 };
    private readonly TextBox fromBox = new TextBox { PlaceholderText = "Year", Width = 72 };
    private readonly TextBox untilBox = new TextBox { PlaceholderText = "goes on", Width = 80 };
    private readonly ComboBox firstBox = new ComboBox { Width = 145 };
    private readonly ComboBox secondBox = new ComboBox { Width = 145 };
    private readonly ComboBox fullnessBox = new ComboBox { Width = 230, ItemsSource = FullnessWords };
    private readonly TextBlock problemText = new TextBlock { Classes = { "problem" }, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly StackPanel secondParent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
    private readonly string key;
    private readonly string? dynastyId;

    /// <summary>Creates the row.</summary>
    /// <param name="house">The house to begin with.</param>
    /// <param name="mapName">For a dynasty of the map: its name; else null.</param>
    public HouseRow(HousePlan house, string? mapName)
    {
        key = house.Key;
        dynastyId = house.DynastyId;
        nameBox.Text = house.Name;
        TypedYear.Write(fromBox, double.IsFinite(house.From) ? house.From : null);  // not a number: nothing readable was typed
        TypedYear.Write(untilBox, house.Until);
        fullnessBox.SelectedIndex = (int)house.Fullness;
        FirstParent = house.FirstParent;
        SecondParent = house.SecondParent;

        Button remove = UiIcon.ButtonWith("Close", "Remove this house");
        remove.Click += (sender, e) => RemoveAsked?.Invoke(this, EventArgs.Empty);
        DockPanel first = new DockPanel();
        DockPanel.SetDock(remove, Dock.Right);
        first.Children.Add(remove);
        StackPanel lines = new StackPanel { Spacing = 4 };
        lines.Children.Add(first);
        if (dynastyId != null)
        {
            first.Children.Add(new TextBlock { Text = mapName + ", on the map", VerticalAlignment = VerticalAlignment.Center });
        }
        else
        {
            secondParent.Children.Add(new TextBlock { Text = "and", VerticalAlignment = VerticalAlignment.Center });
            secondParent.Children.Add(secondBox);
            nameBox.HorizontalAlignment = HorizontalAlignment.Left;
            first.Children.Add(nameBox);
            lines.Children.Add(Line("Founded in", fromBox, new TextBlock { Text = "until", VerticalAlignment = VerticalAlignment.Center }, untilBox));
            lines.Children.Add(Line("Comes from", firstBox, secondParent));
            lines.Children.Add(Line("People", fullnessBox));
        }

        ToolTip.SetTip(nameBox, "Empty: the app picks a name in your lists.");
        ToolTip.SetTip(untilBox, "The year in which the last one dies. Empty: the house goes on after the last year.");
        ToolTip.SetTip(firstBox, "One house: a younger son leaves it and founds this one. Two houses: their wedding, that year, founds it.");
        ToolTip.SetTip(secondBox, "The second house, when a wedding founds this one.");
        lines.Children.Add(problemText);
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(4);
        Padding = new Thickness(8, 6);
        UiColours.Paint(this, BorderBrushProperty, UiColours.LineBrush);
        Child = lines;
        firstBox.SelectionChanged += (sender, e) =>
        {
            FirstParent = Chosen(firstBox, FirstParent);
            ShowSecondParent();
        };
        secondBox.SelectionChanged += (sender, e) => SecondParent = Chosen(secondBox, SecondParent);
    }

    /// <summary>Raised by the cross.</summary>
    public event EventHandler? RemoveAsked;

    /// <summary>The key of the first house it comes from, or null.</summary>
    public string? FirstParent { get; private set; }

    /// <summary>The key of the second one, or null.</summary>
    public string? SecondParent { get; private set; }

    /// <summary>Its key in the plan.</summary>
    public string Key
    {
        get { return key; }
    }

    /// <summary>The house as the boxes say. A year that cannot be read is "not a number": HouseCheck then says so.</summary>
    public HousePlan House
    {
        get
        {
            // One parent alone is always the first one, whichever list it was picked in.
            string? first = FirstParent ?? SecondParent;
            string? second = FirstParent == null ? null : SecondParent;
            return new HousePlan(key)
            {
                Name = (nameBox.Text ?? "").Trim(),
                DynastyId = dynastyId,
                From = TypedYear.ReadOptional(fromBox) ?? double.NaN,
                Until = TypedYear.ReadOptional(untilBox),
                FirstParent = dynastyId == null ? first : null,
                SecondParent = dynastyId == null ? second : null,
                Fullness = (HouseFullness)Math.Max(0, fullnessBox.SelectedIndex),
            };
        }
    }

    /// <summary>Offers the houses it can come from; those chosen stay chosen.</summary>
    /// <param name="others">Every house of the plan.</param>
    public void Offer(IReadOnlyList<HouseChoice> others)
    {
        List<HouseChoice> choices = new List<HouseChoice> { new HouseChoice(null, "Nobody") };
        foreach (HouseChoice other in others)
        {
            if (other.Key != key)
            {
                choices.Add(other);
            }
        }

        FirstParent = Fill(firstBox, choices, FirstParent);
        SecondParent = Fill(secondBox, choices, SecondParent);
        ShowSecondParent();
    }

    /// <summary>Shows, in the empty name box, the name the app drew.</summary>
    /// <param name="name">The name.</param>
    public void ShowDrawnName(string name)
    {
        nameBox.PlaceholderText = name;
    }

    // "and [Nobody]" only means something once there is a first house.
    private void ShowSecondParent()
    {
        secondParent.IsVisible = FirstParent != null || SecondParent != null;
    }

    /// <summary>Says why the house cannot be made.</summary>
    /// <param name="problem">The sentence, or "".</param>
    public void ShowProblem(string problem)
    {
        problemText.Text = problem;
        problemText.IsVisible = problem.Length > 0;
    }

    /// <summary>Puts choices in a list, and selects a key.</summary>
    /// <param name="box">The list.</param>
    /// <param name="choices">The choices.</param>
    /// <param name="key">The key to select.</param>
    /// <returns>The key selected: null when the one asked for is not there.</returns>
    public static string? Fill(ComboBox box, List<HouseChoice> choices, string? key)
    {
        int place = Math.Max(0, choices.FindIndex(choice => choice.Key == key));
        if (box.ItemsSource is not List<HouseChoice> before || !Same(before, choices))
        {
            box.ItemsSource = choices;
        }

        box.SelectedIndex = place;
        return choices[place].Key;
    }

    /// <summary>The key selected in such a list.</summary>
    /// <param name="box">The list.</param>
    /// <param name="before">The key to keep while the list is being filled again.</param>
    /// <returns>The key.</returns>
    public static string? Chosen(ComboBox box, string? before)
    {
        return box.SelectedItem is HouseChoice choice ? choice.Key : before;
    }

    private static bool Same(List<HouseChoice> first, List<HouseChoice> second)
    {
        bool same = first.Count == second.Count;
        for (int i = 0; same && i < first.Count; i++)
        {
            same = first[i] == second[i];
        }

        return same;
    }

    private static StackPanel Line(string label, params Control[] controls)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 90, VerticalAlignment = VerticalAlignment.Center });
        line.Children.AddRange(controls);
        return line;
    }
}
