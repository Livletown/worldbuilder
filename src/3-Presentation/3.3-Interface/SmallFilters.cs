// SmallFilters.cs (subset 3.3 Interface)
//
// WHAT: two short filters for the lists whose objects have no tags, no
// attributes and no life of their own (0.59.0):
//   - NumberRangeFilter: "Number from [    ] to [    ]", for the dates;
//   - ChoiceFilter: "Holding [any names v]", for the name lists.
// The other lists use ObjectFilterPanel.cs.
//
// WHY APART: the common filter asks for ONE date; a date list is narrowed
// to a span, and a name list has no date at all.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Keeps the rows whose date lies between two numbers, both included (see the file header).</summary>
public sealed class NumberRangeFilter : UserControl, IListFilter
{
    private readonly TextBox fromBox = new TextBox { PlaceholderText = "first number", Width = 110 };
    private readonly TextBox toBox = new TextBox { PlaceholderText = "last number", Width = 110 };
    private readonly Button clear = new Button { Content = "Clear", IsEnabled = false };
    private readonly TextBlock problem = new TextBlock { Classes = { "problem" }, VerticalAlignment = VerticalAlignment.Center, IsVisible = false };
    private bool filling;  // true while the boxes are set by code

    /// <summary>Creates the filter; it keeps everything at first.</summary>
    /// <param name="label">The words before the first box, for example "Number from".</param>
    public NumberRangeFilter(string label)
    {
        fromBox.TextChanged += (sender, e) => Tell();
        toBox.TextChanged += (sender, e) => Tell();
        clear.Click += (sender, e) =>
        {
            Clear();
            Changed?.Invoke(this, EventArgs.Empty);
        };
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2) };
        TextBlock words = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
        TextBlock to = new TextBlock { Text = "to", VerticalAlignment = VerticalAlignment.Center };
        foreach (Control control in new Control[] { words, fromBox, to, toBox, clear, problem })
        {
            control.Margin = new Thickness(0, 0, 8, 4);
            line.Children.Add(control);
        }

        Content = line;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsUsed
    {
        get { return Limit(fromBox) != null || Limit(toBox) != null; }
    }

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public IReadOnlyList<double?> Dates => Array.Empty<double?>();

    /// <inheritdoc />
    public void Follow()
    {
    }

    /// <inheritdoc />
    public bool Keeps(ObjectRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        double from = Limit(fromBox) ?? double.NegativeInfinity;
        double to = Limit(toBox) ?? double.PositiveInfinity;
        return row.Date == null || (row.Date >= from && row.Date <= to);
    }

    /// <inheritdoc />
    public void Clear()
    {
        filling = true;
        fromBox.Text = "";
        toBox.Text = "";
        filling = false;
        ShowWhatApplies();
    }

    private void Tell()
    {
        if (!filling)
        {
            ShowWhatApplies();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ShowWhatApplies()
    {
        bool wrong = IsWrong(fromBox) || IsWrong(toBox);
        problem.Text = wrong ? "Not a number: no limit on that side." : "";
        problem.IsVisible = wrong;
        clear.IsEnabled = (fromBox.Text ?? "").Length > 0 || (toBox.Text ?? "").Length > 0;
    }

    // The number typed, or null for no limit (an empty box, or a typing mistake).
    private static double? Limit(TextBox box)
    {
        return CharacterDate.TryReadNumber(box.Text ?? "", out double? number) ? number : null;
    }

    private static bool IsWrong(TextBox box)
    {
        return !CharacterDate.TryReadNumber(box.Text ?? "", out _);
    }
}

/// <summary>One line of a <see cref="ChoiceFilter"/>.</summary>
/// <param name="Name">Its words, for example "male first names".</param>
/// <param name="Keeps">Tells which rows stay when it is chosen.</param>
public sealed record FilterChoice(string Name, Func<ObjectRow, bool> Keeps);

/// <summary>Keeps the rows that fit the line chosen in a drop-down list (see the file header).</summary>
public sealed class ChoiceFilter : UserControl, IListFilter
{
    private readonly IReadOnlyList<FilterChoice> choices;
    private readonly ComboBox box = new ComboBox { MinWidth = 150 };
    private bool filling;  // true while the box is set by code

    /// <summary>Creates the filter; it keeps everything at first.</summary>
    /// <param name="label">The words before the list, for example "Holding".</param>
    /// <param name="all">The first line, which keeps every row, for example "any names".</param>
    /// <param name="choices">The other lines.</param>
    public ChoiceFilter(string label, string all, IReadOnlyList<FilterChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        this.choices = choices;
        List<string> names = new List<string> { all };
        foreach (FilterChoice choice in choices)
        {
            names.Add(choice.Name);
        }

        box.ItemsSource = names;
        box.SelectedIndex = 0;
        box.SelectionChanged += (sender, e) =>
        {
            if (!filling)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        };
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 2, 0, 6) };
        line.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(box);
        Content = line;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public bool IsUsed
    {
        get { return box.SelectedIndex > 0; }
    }

    /// <inheritdoc />
    public string CountNote => "";

    /// <inheritdoc />
    public IReadOnlyList<double?> Dates => Array.Empty<double?>();

    /// <inheritdoc />
    public void Follow()
    {
    }

    /// <inheritdoc />
    public bool Keeps(ObjectRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return !IsUsed || choices[box.SelectedIndex - 1].Keeps(row);
    }

    /// <inheritdoc />
    public void Clear()
    {
        filling = true;
        box.SelectedIndex = 0;
        filling = false;
    }
}
