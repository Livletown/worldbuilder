// ElectionsParties.cs (subset 3.3 Interface)
//
// WHAT: the page "Parties" of the Elections window: one table. A column for each
// party and one for the wish to vote; a line for everybody and one for each
// value of each trait. Each box says how much those people like that party
// (LeaningCell.cs). A click on a party's name shows its settings under the table.
//
// WHY ONE TABLE: it answers "who votes for whom" in one look, by lines (what do
// workers think?) and by columns (who supports the Greens?).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The parties of a country (see the file header).</summary>
internal sealed class ElectionsParties : ElectionsPage
{
    private const double RowHeight = 28;
    private string? openParty;  // the party whose settings are shown under the table

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsParties(ElectionDesk desk)
        : base(desk)
    {
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        StackPanel page = new StackPanel { Spacing = 6 };
        page.Children.Add(Heading("Who likes which party", "Click or drag in a box: to the right, these people like the party; to the left, they do not. The arrow keys work too.\n\n"
            + "What a person feels is the sum of the lines they belong to: a young worker has the line Everybody, the line Young and the line Workers. "
            + "The first line is how popular a party is with everybody.\n\nThe column Go and vote says who takes part more often than others."));
        page.Children.Add(Wide(Table(society)));
        int open = new List<Party>(society.Parties).FindIndex(one => one.Id == openParty);
        if (open >= 0)
        {
            page.Children.Add(PartySettings(society, open));
        }

        page.Children.Add(Push("+ Add a party", AddParty));
        page.Children.Add(Remark("Click on a party's name to change its name, its colour or its years. The parties sit in parliament in this order, from left to right."));
        return page;
    }

    private Control Table(Society society)
    {
        Grid table = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        table.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        AddRow(table);
        for (int p = 0; p <= society.Parties.Count; p++)
        {
            table.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            Put(table, p < society.Parties.Count ? PartyName(society, p) : VoteName(), 0, p + 1);
        }

        AddLine(table, society, "Everybody", "Everybody", "", false);
        foreach (Trait trait in society.Traits)
        {
            AddRow(table);
            Put(table, new TextBlock { Text = trait.Name, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 6, 0, 2) }, table.RowDefinitions.Count - 1, 0);
            foreach (TraitValue value in trait.Values)
            {
                AddLine(table, society, value.Name, trait.Name + " " + value.Name, value.Id, true);
            }
        }

        return table;
    }

    private static void AddRow(Grid table)
    {
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto) { MinHeight = RowHeight });
    }

    private void AddLine(Grid table, Society society, string shown, string who, string valueId, bool indented)
    {
        AddRow(table);
        int row = table.RowDefinitions.Count - 1;
        TextBlock name = new TextBlock
        {
            Text = shown, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(indented ? 10 : 0, 0, 10, 0), MaxWidth = 130,
            TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = indented ? FontWeight.Normal : FontWeight.SemiBold,
        };
        Put(table, name, row, 0);
        for (int p = 0; p <= society.Parties.Count; p++)
        {
            Party? party = p < society.Parties.Count ? society.Parties[p] : null;
            string key = NumberTable.Key(party?.Id ?? Society.TurnoutKey, valueId);
            LeaningCell cell = new LeaningCell("Leaning:" + key, society.Leanings.Of(key), who, party?.Name ?? "",
                value => Desk.Try(now => now with { Leanings = now.Leanings.With(key, value) }),
                value => Desk.Change(party == null ? "Change who goes and votes" : "Change who likes " + party.Name, now => now with { Leanings = now.Leanings.With(key, value) }))
            {
                Margin = new Thickness(party == null ? 12 : 2, 1, 2, 1),
            };
            Put(table, cell, row, p + 1);
        }
    }

    private static void Put(Grid table, Control control, int row, int column)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        table.Children.Add(control);
    }

    private static Control VoteName()
    {
        return new TextBlock { Text = "Go and vote", FontWeight = FontWeight.SemiBold, Width = LeaningCell.UsualWidth, TextWrapping = TextWrapping.Wrap, FontSize = 12, Margin = new Thickness(12, 0, 0, 2), VerticalAlignment = VerticalAlignment.Bottom, TextAlignment = TextAlignment.Center };
    }

    // The head of a column: the party's colour and name; a click opens its settings.
    private Control PartyName(Society society, int index)
    {
        Party party = society.Parties[index];
        StackPanel content = new StackPanel { Spacing = 3, Width = LeaningCell.UsualWidth };
        content.Children.Add(new Border { Height = 5, CornerRadius = new CornerRadius(2), Background = ColourButton.BrushOf(party.Colour) });
        content.Children.Add(new TextBlock { Text = party.Name, FontSize = 11.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center });
        Button button = new Button { Name = "Party:" + party.Id, Content = content, Classes = { "icon" }, Padding = new Thickness(2), VerticalAlignment = VerticalAlignment.Bottom };
        ToolTip.SetTip(button, party.Name + ": click to change it");
        button.Click += (sender, e) =>
        {
            openParty = openParty == party.Id ? null : party.Id;
            MakeAgain();
        };
        return button;
    }

    private Control PartySettings(Society society, int index)
    {
        Party party = society.Parties[index];
        StackPanel settings = new StackPanel { Spacing = 4 };
        settings.Children.Add(Line(
            new ColourButton(party.Colour, party.Name, colour => Desk.ChangeParty(party.Id, "Change party colour", now => now with { Colour = colour })),
            new TextField("PartyName", party.Name, text => Desk.ChangeParty(party.Id, "Rename party", now => now with { Name = text })) { Width = 180 }));
        settings.Children.Add(YearLine(party, "Founded in", "PartyFrom", party.From, society.Start, (now, year) => now with { From = year }));
        settings.Children.Add(YearLine(party, "Dissolved in", "PartyUntil", party.Until, society.End, (now, year) => now with { Until = year }));

        Button left = UiIcon.ButtonWith("Previous", "Move to the left");
        left.Click += (sender, e) => Move(party.Id, -1);
        left.IsEnabled = index > 0;
        Button right = UiIcon.ButtonWith("Next", "Move to the right");
        right.Click += (sender, e) => Move(party.Id, 1);
        right.IsEnabled = index < society.Parties.Count - 1;
        settings.Children.Add(Line(left, right, Push("Remove", () => Desk.Change("Remove party", now => SocietyEditing.WithoutParty(now, party.Id)))));
        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = settings };
    }

    // "[x] Founded in [1950]": without the tick, the party is there from the start (or to the end).
    private WrapPanel YearLine(Party party, string words, string name, double? year, double usual, Func<Party, double?, Party> with)
    {
        CheckBox tick = new CheckBox { Content = words, IsChecked = year != null, Width = 120 };
        NumberField box = new NumberField(name, year ?? usual, -1e6, 1e6, value => Desk.ChangeParty(party.Id, "Change party years", now => with(now, value))) { IsEnabled = year != null };
        tick.IsCheckedChanged += (sender, e) => Desk.ChangeParty(party.Id, "Change party years", now => with(now, tick.IsChecked == true ? usual : null));
        return Line(tick, box);
    }

    private void Move(string partyId, int by)
    {
        Desk.Change("Move party", now =>
        {
            List<Party> parties = new List<Party>(now.Parties);
            int from = parties.FindIndex(one => one.Id == partyId);
            if (from < 0 || from + by < 0 || from + by >= parties.Count)
            {
                return now;
            }

            (parties[from], parties[from + by]) = (parties[from + by], parties[from]);
            return now with { Parties = parties };
        });
    }

    private void AddParty()
    {
        Desk.Change("Add party", now =>
        {
            string name = ElectionsPeople.FreeName("New party", new List<Party>(now.Parties).ConvertAll(one => one.Name));
            Party party = new Party(SocietyBook.NewId("pa"), name) { Colour = FreeColour(now) };
            openParty = party.Id;
            return SocietyEditing.WithParty(now, party);
        });
    }

    // The first usual colour no party has yet.
    private static Model.Attributes.MapColour FreeColour(Society society)
    {
        List<Party> parties = new List<Party>(society.Parties);
        for (int i = 0; i < ElectionColours.Count; i++)
        {
            if (!parties.Exists(one => one.Colour == ElectionColours.At(i)))
            {
                return ElectionColours.At(i);
            }
        }

        return ElectionColours.At(society.Parties.Count);
    }
}
