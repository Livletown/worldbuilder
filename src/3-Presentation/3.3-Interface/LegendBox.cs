// LegendBox.cs (subset 3.3 Interface)
//
// WHAT: the legend of the shown map mode (step 8), drawn as a small box:
//   Culture
//   [■] Breton      12
//   [■] Norman       7
//   [■] (no value)   3
// For a number attribute: a gradient bar from the scale's low colour to
// its high colour, its two ends written below, then the smallest and
// largest values found on the map. A long list (hundreds of groups) shows
// its first MostLines lines and then "... and 980 more".
//
// WHY: the legend's CONTENT comes from the model (MapLegend, subset 1.3),
// so the screen and later exported pictures (step 11) agree; this box only
// draws it. "(no value)" uses the same neutral grey as the map
// (AttributeColouring.NoValueColour), so its square matches the provinces.
//
// WHY A FIXED TEXT COLOUR (step 10b): the box is always nearly white, but
// text takes the computer's theme colour by default. With a dark theme
// (macOS or Windows "dark mode") the text was white on white: only the
// coloured squares could be seen, not the names beside them. The box now
// sets its own dark text colour, which every line inside inherits.
//
// FLAGS (format 1.20): in a map mode of states, a line whose state has a
// flag at the date shown shows it after the colour square (FlagOfState,
// given by the main window). Exported legends show no flags (spec 2.6:
// "not in exported pictures for now").
//
// WHY A LIMIT, AND NO MOUSE: the review of step 8 measured about 380 ms to
// build a box of 1,000 lines, and the legend is made again after every
// edit. Twenty lines take a few milliseconds and fit beside the map, so
// the box needs no scroll bar; it then lets every click and mouse-wheel
// turn pass through to the map below (IsHitTestVisible = false).

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws a map mode's legend (see the file header).</summary>
public sealed class LegendBox : UserControl
{
    /// <summary>Most coloured lines shown; the rest are summed up in one last line.</summary>
    public const int MostLines = 20;

    /// <summary>The colour of all text in the box: dark grey, readable on its nearly white background in any theme.</summary>
    public static readonly Color TextColour = Color.FromRgb(0x1E, 0x22, 0x26);

    private readonly StackPanel content = new StackPanel { Spacing = 3 };

    /// <summary>Creates an empty legend box.</summary>
    public LegendBox()
    {
        IsHitTestVisible = false;

        // Inherited by every TextBlock inside (see "WHY A FIXED TEXT COLOUR").
        Foreground = new SolidColorBrush(TextColour);
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0xC8, 0xCD, 0xD2)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 6),
            Child = content,
        };
    }

    /// <summary>
    /// Gives the flag picture of a state at the date shown (by state ID), or
    /// null for none (format 1.20); when set, the lines of a map mode of
    /// states show the state's flag beside its colour.
    /// </summary>
    public Func<string, IImage?>? FlagOfState { get; set; }

    /// <summary>The legend shown, or null before the first one.</summary>
    public MapLegend? Shown { get; private set; }

    /// <summary>Shows another legend (replaces the whole box).</summary>
    /// <param name="legend">The legend to show.</param>
    public void Show(MapLegend legend)
    {
        Shown = legend;
        content.Children.Clear();
        content.Children.Add(new TextBlock { Text = legend.Title, FontWeight = FontWeight.Bold });
        if (legend.Note.Length > 0)
        {
            content.Children.Add(new TextBlock { Text = legend.Note, Opacity = 0.75, TextWrapping = TextWrapping.Wrap, MaxWidth = 220 });
        }

        if (legend.Scale != null)
        {
            AddGradient(legend);
        }

        if (legend.Entries.Count == 0)
        {
            return;
        }

        // The lines go in a grid (square, name, count). Past MostLines,
        // only "(no value)" (always last) is still shown, after a summary line.
        Grid lines = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        int hidden = 0;
        for (int i = 0; i < legend.Entries.Count; i++)
        {
            bool isNoValue = legend.Entries[i].Colour == null;
            if (i >= MostLines && !isNoValue)
            {
                hidden++;
                continue;
            }

            int row = lines.RowDefinitions.Count;
            LegendEntry entry = legend.Entries[i];
            lines.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            AddCell(lines, ColourAndFlag(entry), row, 0);
            AddCell(lines, new TextBlock { Text = entry.Label, Margin = new Thickness(6, 1, 12, 1), VerticalAlignment = VerticalAlignment.Center }, row, 1);
            AddCell(lines, new TextBlock
            {
                Text = entry.ProvinceCount.ToString(CultureInfo.InvariantCulture),
                Opacity = 0.7,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
            }, row, 2);
        }

        content.Children.Add(lines);
        if (hidden > 0)
        {
            content.Children.Add(new TextBlock { Text = "... and " + hidden + " more", Opacity = 0.75 });
        }
    }

    // The gradient bar of a number attribute, its two ends, and the values found.
    private void AddGradient(MapLegend legend)
    {
        NumberScale scale = legend.Scale!;
        LinearGradientBrush gradient = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.5, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.5, RelativeUnit.Relative),
        };
        gradient.GradientStops.Add(new GradientStop(ToColour(scale.LowColour), 0));
        gradient.GradientStops.Add(new GradientStop(ToColour(scale.HighColour), 1));
        content.Children.Add(new Border { Height = 14, Width = 200, Background = gradient, HorizontalAlignment = HorizontalAlignment.Left });

        DockPanel ends = new DockPanel { Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
        TextBlock high = new TextBlock { Text = AttributeColours.FormatNumber(scale.High) };
        DockPanel.SetDock(high, Dock.Right);
        ends.Children.Add(high);
        ends.Children.Add(new TextBlock { Text = AttributeColours.FormatNumber(scale.Low) });
        content.Children.Add(ends);

        string found = legend.SmallestValue == null
            ? "No province has a number yet."
            : "On the map: " + AttributeColours.FormatNumber(legend.SmallestValue.Value) + " to "
                + AttributeColours.FormatNumber(legend.LargestValue!.Value) + " (" + legend.NumberCount + " provinces)";
        content.Children.Add(new TextBlock { Text = found, Opacity = 0.75 });
    }

    // The line's colour square, followed by the state's flag when it has one (format 1.20).
    private Control ColourAndFlag(LegendEntry entry)
    {
        IImage? flag = entry.StateId == null || FlagOfState == null ? null : FlagOfState(entry.StateId);
        if (flag == null)
        {
            return ColourSquare(entry.Colour);
        }

        StackPanel both = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        both.Children.Add(ColourSquare(entry.Colour));
        Size size = FlagPictures.SizeAtHeight(flag, 14);
        both.Children.Add(new Image { Source = flag, Width = size.Width, Height = size.Height, VerticalAlignment = VerticalAlignment.Center });
        return both;
    }

    // A 14-pixel square of a colour; null means "no value" (the map's grey).
    private static Border ColourSquare(MapColour? colour)
    {
        Color fill = colour == null ? AttributeColouring.NoValueColour : ToColour(colour.Value);
        return new Border
        {
            Width = 14,
            Height = 14,
            Background = new SolidColorBrush(fill),
            BorderBrush = new SolidColorBrush(MapPainter.BorderColour),
            BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static void AddCell(Grid grid, Control cell, int row, int column)
    {
        Grid.SetRow(cell, row);
        Grid.SetColumn(cell, column);
        grid.Children.Add(cell);
    }

    private static Color ToColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}
