// StatePanelParts.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatePanel class ("partial class"): the small
// pieces the card is built from: a heading in capitals ("RULER"), the
// "name   ■ value" lines of the chosen attributes, the lines of the
// assemblies (functions of several seats, each with a "Parliament"
// button, 0.44.0), a row of buttons, a
// name drawn as a link, and a brush of a map colour.
//
// WHY A SEPARATE FILE: StatePanel.cs says what the card shows and in which
// order; these pieces say how one part looks. Keeping them apart keeps
// each file short (CLAUDE.md, rule 5).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The small pieces of the state panel (see the file header).</summary>
public sealed partial class StatePanel
{
    // A small heading in capitals: "RULER", "STATE".
    private static TextBlock MakeHeading(string text)
    {
        return new TextBlock
        {
            Text = text.ToUpperInvariant(),
            [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize),
            FontWeight = FontWeight.SemiBold,
            LetterSpacing = 0.8,
            [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush),
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
    }

    // "Name   ■ value" lines, the names in a column of their own.
    private static Grid MakeLines(IReadOnlyList<SummaryLine> lines)
    {
        Grid grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 1, 0, 0) };
        for (int i = 0; i < lines.Count; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            TextBlock name = new TextBlock { Text = lines[i].Name, [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush), Margin = new Thickness(0, 1, 10, 1) };
            Grid.SetRow(name, i);
            grid.Children.Add(name);
            StackPanel value = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(0, 1) };
            if (lines[i].Colour is MapColour colour)
            {
                value.Children.Add(new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(2), Background = BrushOf(colour), VerticalAlignment = VerticalAlignment.Center });
            }

            value.Children.Add(new TextBlock { Text = lines[i].Value, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            Grid.SetRow(value, i);
            Grid.SetColumn(value, 1);
            grid.Children.Add(value);
        }

        return grid;
    }

    // One line per function of several seats: "Council of Ten   8 of 10 seats   [Parliament]".
    private Grid MakeAssemblies(IReadOnlyList<AssemblySummary> assemblies)
    {
        Grid grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        for (int i = 0; i < assemblies.Count; i++)
        {
            AssemblySummary assembly = assemblies[i];
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            TextBlock name = new TextBlock { Text = assembly.Name, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetRow(name, i);
            grid.Children.Add(name);
            TextBlock seats = new TextBlock
            {
                Text = assembly.Filled + " of " + assembly.Seats,
                [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardSoftTextBrush),
                [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize),
                Margin = new Thickness(8, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };
            ToolTip.SetTip(seats, "Seats held at the date shown, of all its seats");
            Grid.SetRow(seats, i);
            Grid.SetColumn(seats, 1);
            grid.Children.Add(seats);
            Button open = new Button { Content = "Parliament", [!Button.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), Padding = new Thickness(8, 2), Margin = new Thickness(0, 2) };
            ToolTip.SetTip(open, "Show its seats as a parliament, coloured by party, faith or dynasty, with a legend");
            string functionId = assembly.FunctionId;
            open.Click += (sender, e) => ParliamentRequested?.Invoke(this, functionId);
            Grid.SetRow(open, i);
            Grid.SetColumn(open, 2);
            grid.Children.Add(open);
        }

        return grid;
    }

    // A row of small buttons.
    private static WrapPanel MakeButtonRow(IEnumerable<(string Text, string Tip, Action Click)> buttons)
    {
        WrapPanel row = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        foreach ((string text, string tip, Action click) in buttons)
        {
            Button button = new Button { Content = text, [!Button.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), Padding = new Thickness(8, 2), Margin = new Thickness(0, 0, 6, 4) };
            ToolTip.SetTip(button, tip);
            button.Click += (sender, e) => click();
            row.Children.Add(button);
        }

        return row;
    }

    // A name that can be clicked, drawn as a link.
    private static Button MakeLink(string text, string tip, Action click)
    {
        Button link = new Button
        {
            Content = text,
            Padding = new Thickness(0),
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            [!Button.ForegroundProperty] = UiColours.Live(UiColours.CardLinkBrush),
            VerticalAlignment = VerticalAlignment.Center,
        };
        ToolTip.SetTip(link, tip);
        link.Click += (sender, e) => click();
        return link;
    }

    private static IBrush BrushOf(MapColour colour)
    {
        return new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue));
    }
}
