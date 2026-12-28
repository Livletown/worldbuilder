// ElectionsPartiesTable.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsParties class ("partial class"): draws the
// table, column by column and line by line: the names of the parties at the top,
// one line for each trait (folded or not), one for each of its values.
// WHY APART: ElectionsParties.cs decides what is shown; this file draws it.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The lines and columns of the table of parties (see the file header).</summary>
internal sealed partial class ElectionsParties
{
    // The columns: the names, one for each party, and "go and vote". The heads and the table have the same, so they stay one under the other.
    private Grid Columns()
    {
        Grid table = new Grid();
        table.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(NameWidth)));
        for (int p = 0; p <= shown.Count; p++)
        {
            table.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star) { MinWidth = LeaningCell.LeastWidth + 2, MaxWidth = LeaningCell.UsualWidth + 4 });
        }

        return table;
    }

    private static void AddRow(Grid table)
    {
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
    }

    // A trait: a click folds or unfolds it; folded, it shows where its values stand for each party.
    private void AddTraitLine(Grid table, Society society, Trait trait, bool open)
    {
        AddRow(table);
        int row = table.RowDefinitions.Count - 1;
        StackPanel words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        words.Children.Add(FoldArrow(open));
        words.Children.Add(new TextBlock { Text = trait.Name, FontWeight = FontWeight.SemiBold, MaxWidth = NameWidth - 24, TextTrimming = TextTrimming.CharacterEllipsis });
        Button name = new Button { Name = "Fold:" + trait.Id, Content = words, Classes = { "icon" }, Padding = new Thickness(0, 2), Margin = new Thickness(0, open ? 3 : 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        name.Click += (sender, e) => Toggle(trait.Id, open);
        Put(table, name, row, 0);
        for (int p = 0; p <= shown.Count && !open; p++)
        {
            string party = p < shown.Count ? shown[p].Id : Society.TurnoutKey;
            LeaningMarks marks = new LeaningMarks(trait.Values) { Margin = CellMargin(p == shown.Count) };
            followers.Add(leanings => marks.Show(value => leanings.Of(NumberTable.Key(party, value.Id))));
            followers[^1](society.Leanings);
            marks.PointerPressed += (sender, e) => Toggle(trait.Id, open);
            Put(table, marks, row, p + 1);
        }
    }

    private void Toggle(string traitId, bool isOpen)
    {
        if ((find.Text ?? "").Length > 0)
        {
            // A click on a trait found: the search is over, and this trait is shown whole.
            folds[traitId] = false;
            find.Text = "";  // this makes the page again
            return;
        }

        folds[traitId] = isOpen;
        MakeAgain();
    }

    private void AddLine(Grid table, Society society, string words, string who, string valueId, bool indented)
    {
        AddRow(table);
        int row = table.RowDefinitions.Count - 1;
        TextBlock name = new TextBlock
        {
            Text = words, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(indented ? 16 : 0, 0, 6, 0),
            TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = indented ? FontWeight.Normal : FontWeight.SemiBold,
        };
        ToolTip.SetTip(name, words);
        Put(table, name, row, 0);
        for (int p = 0; p <= shown.Count; p++)
        {
            Party? party = p < shown.Count ? shown[p] : null;
            string key = NumberTable.Key(party?.Id ?? Society.TurnoutKey, valueId);
            LeaningCell cell = new LeaningCell("Leaning:" + key, society.Leanings.Of(key), who, party?.BothNames ?? "",
                value => Desk.Try(now => now with { Leanings = now.Leanings.With(key, value) }),
                value => Desk.Change(party == null ? "Change who goes and votes" : "Change who likes " + party.Name, now => now with { Leanings = now.Leanings.With(key, value) }))
            {
                Margin = CellMargin(party == null),
            };
            followers.Add(leanings => cell.Follow(leanings.Of(key)));
            Put(table, cell, row, p + 1);
        }
    }

    // "Go and vote" is no party: it stands a little apart.
    private static Thickness CellMargin(bool isVote)
    {
        return new Thickness(isVote ? 5 : 1, 1, 1, 1);
    }

    private static void Put(Grid table, Control control, int row, int column)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        table.Children.Add(control);
    }

    // The words over a column: upright when the columns are narrow.
    private static Control ColumnWords(string words, bool isUpright)
    {
        TextBlock text = new TextBlock { Text = words, FontSize = isUpright ? 12.5 : 12, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        if (!isUpright)
        {
            text.TextWrapping = TextWrapping.Wrap;
            text.MaxLines = 2;
            text.TextAlignment = TextAlignment.Center;
            return text;
        }

        text.MaxWidth = 104;
        return new LayoutTransformControl { Child = text, LayoutTransform = new RotateTransform(-90), HorizontalAlignment = HorizontalAlignment.Center };
    }

    // The head of a column: the party's name and colour; a click opens its settings.
    private Button PartyName(Party party, bool isUpright)
    {
        StackPanel content = new StackPanel { Spacing = 3 };
        content.Children.Add(ColumnWords(party.NameInShort, isUpright));
        content.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(2), Background = ColourButton.BrushOf(party.Colour) });
        Button button = new Button
        {
            Name = "Party:" + party.Id, Content = content, Classes = { "icon" }, Padding = new Thickness(1, 2), VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        ToolTip.SetTip(button, party.BothNames + ": click to change it");
        button.Click += (sender, e) =>
        {
            openParty = openParty == party.Id ? null : party.Id;
            MakeAgain();
        };
        return button;
    }
}
