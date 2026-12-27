// WeddingRow.cs (subset 3.3 Interface)
//
// WHAT: the boxes of one wedding between two houses in "Generate people > Houses":
//   [House Alding v] and [House Carrow v] in [1066]  [×]
//   who married, or why it cannot be

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The boxes of one wedding (see the file header).</summary>
internal sealed class WeddingRow : Border
{
    private readonly ComboBox firstBox = new ComboBox { Width = 135 };
    private readonly ComboBox secondBox = new ComboBox { Width = 135 };
    private readonly TextBox yearBox = new TextBox { PlaceholderText = "Year", Width = 66 };
    private readonly TextBlock words = new TextBlock { TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private string? first;
    private string? second;

    /// <summary>Creates the row.</summary>
    /// <param name="wedding">The wedding to begin with.</param>
    public WeddingRow(WeddingPlan wedding)
    {
        first = wedding.FirstHouse;
        second = wedding.SecondHouse;
        TypedYear.Write(yearBox, wedding.Year);
        Button remove = UiIcon.ButtonWith("Close", "Remove this wedding");
        remove.Click += (sender, e) => RemoveAsked?.Invoke(this, EventArgs.Empty);
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        line.Children.Add(firstBox);
        line.Children.Add(new TextBlock { Text = "and", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(secondBox);
        line.Children.Add(new TextBlock { Text = "in", VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(yearBox);
        line.Children.Add(remove);
        StackPanel lines = new StackPanel { Spacing = 4 };
        lines.Children.Add(line);
        lines.Children.Add(words);
        BorderThickness = new Thickness(1);
        CornerRadius = new CornerRadius(4);
        Padding = new Thickness(8, 6);
        UiColours.Paint(this, BorderBrushProperty, UiColours.LineBrush);
        Child = lines;
        firstBox.SelectionChanged += (sender, e) => first = HouseRow.Chosen(firstBox, first);
        secondBox.SelectionChanged += (sender, e) => second = HouseRow.Chosen(secondBox, second);
    }

    /// <summary>Raised by the cross.</summary>
    public event EventHandler? RemoveAsked;

    /// <summary>The wedding as the boxes say.</summary>
    public WeddingPlan Wedding
    {
        get { return new WeddingPlan(first ?? "", second ?? "", TypedYear.TryRead(yearBox, out double year) ? year : 0); }
    }

    /// <summary>Offers the houses; those chosen stay chosen.</summary>
    /// <param name="houses">Every house of the plan, at least one.</param>
    public void Offer(IReadOnlyList<HouseChoice> houses)
    {
        first = HouseRow.Fill(firstBox, new List<HouseChoice>(houses), first);
        second = HouseRow.Fill(secondBox, new List<HouseChoice>(houses), second);
    }

    /// <summary>Writes who married, or why not.</summary>
    /// <param name="text">The words, or "".</param>
    /// <param name="worked">False to write them as a problem.</param>
    public void ShowWords(string text, bool worked)
    {
        words.Text = text;
        words.IsVisible = text.Length > 0;
        words.Classes.Set("problem", !worked);
    }
}
