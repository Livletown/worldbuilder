// ElectionsParties.cs (subset 3.3 Interface)
//
// WHAT: the page "Parties" of the Elections window: one table. A column for each
// party and one for the wish to vote; a line for everybody and one for each
// value of each trait. Each box says how much those people like that party
// (LeaningCell.cs). A click on a party's name shows its settings under the table.
//
// WITH MANY TRAITS (fifteen, with sixty values) the table would be endless: each
// trait then folds into one line that still shows where its values stand
// (LeaningMarks.cs), a search box finds a value by a few letters, and the names of
// the parties stay in view. With many parties the columns get narrower.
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
    private const double NameWidth = 134;     // the first column
    private const int ShortTable = 18;        // up to that many values, the table begins unfolded and needs no search box
    private const int WideColumns = 5;        // up to that many parties, their names are written from left to right
    private readonly Dictionary<string, bool> folds = new Dictionary<string, bool>(StringComparer.Ordinal);  // what the user folded (true) or unfolded
    private readonly TextBox find = new TextBox { Name = "FindTrait", PlaceholderText = "Find", Width = 110, MinHeight = 26, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button foldAll = new Button { Name = "FoldAll", VerticalAlignment = VerticalAlignment.Center };
    private string? openParty;  // the party whose settings are shown under the table

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsParties(ElectionDesk desk)
        : base(desk)
    {
        find.TextChanged += (sender, e) => MakeAgain();
        foldAll.Click += (sender, e) => FoldOrUnfoldAll();
        Control heading = Heading("Who likes which party", "Click or drag in a box: to the right, these people like the party; to the left, they do not. The arrow keys work too.\n\n"
            + "What a person feels is the sum of the lines they belong to: a young worker has the line Everybody, the line Young and the line Workers. "
            + "The first line is how popular a party is with everybody.\n\nA folded trait shows a small mark for each of its values: green at the right for those who like the party, red at the left for those who do not. Click on it to unfold it.\n\n"
            + "The column Go and vote says who takes part more often than others.\n\nClick on a party's name to change its name, its colour, its years or its place. The parties sit in parliament in this order, from left to right.");
        StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        right.Children.Add(find);
        right.Children.Add(foldAll);
        DockPanel.SetDock(right, Dock.Right);
        DockPanel line = new DockPanel { Margin = new Thickness(2, 6, 14, 0) };
        line.Children.Add(right);
        line.Children.Add(heading);
        Tools.Content = line;
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        bool isLong = Values(society) > ShortTable;
        find.IsVisible = isLong;
        foldAll.IsVisible = isLong;
        foldAll.Content = IsAnyOpen(society) ? "Fold all" : "Unfold all";
        LeastWidth = NameWidth + ((society.Parties.Count + 1) * (LeaningCell.LeastWidth + 2)) + 40;

        Grid table = Columns(society);
        string letters = isLong ? (find.Text ?? "").Trim() : "";
        if (letters.Length == 0)
        {
            AddLine(table, society, "Everybody", "Everybody", "", false);
        }

        foreach (Trait trait in society.Traits)
        {
            // Searching shows the values with these letters, or all those of a trait with these letters.
            bool isNamed = letters.Length == 0 || Has(trait.Name, letters);
            List<TraitValue> values = new List<TraitValue>(trait.Values).FindAll(value => isNamed || Has(value.Name, letters));
            if (values.Count == 0 && !isNamed)
            {
                continue;
            }

            bool open = letters.Length > 0 || IsOpen(society, trait);
            AddTraitLine(table, society, trait, open);
            foreach (TraitValue value in open ? values : new List<TraitValue>())
            {
                AddLine(table, society, value.Name, trait.Name + " " + value.Name, value.Id, true);
            }
        }

        return table;
    }

    /// <summary>The names of the parties stay over the table, however far one scrolls.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The heads of the columns.</returns>
    protected override Control MakeTop(Society society)
    {
        Grid heads = Columns(society);
        AddRow(heads);
        Button add = Push("+ Add a party", AddParty);
        add.VerticalAlignment = VerticalAlignment.Bottom;
        add.Margin = new Thickness(0, 0, 0, 4);
        Put(heads, add, 0, 0);
        bool isUpright = society.Parties.Count > WideColumns;
        for (int p = 0; p < society.Parties.Count; p++)
        {
            Put(heads, PartyName(society.Parties[p], isUpright), 0, p + 1);
        }

        Control vote = ColumnWords("Go and vote", isUpright);
        vote.VerticalAlignment = VerticalAlignment.Bottom;
        vote.Margin = new Thickness(isUpright ? 10 : 0, 0, 0, 12);
        Put(heads, vote, 0, society.Parties.Count + 1);
        return heads;
    }

    /// <summary>The settings of the party clicked, always in view under the table.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The settings; null when no party is open.</returns>
    protected override Control? MakeBottom(Society society)
    {
        int open = new List<Party>(society.Parties).FindIndex(one => one.Id == openParty);
        return open < 0 ? null : PartySettings(society, open);
    }

    private static bool Has(string name, string letters)
    {
        return name.Contains(letters, StringComparison.CurrentCultureIgnoreCase);
    }

    private static int Values(Society society)
    {
        int count = 0;
        foreach (Trait trait in society.Traits)
        {
            count += trait.Values.Count;
        }

        return count;
    }

    private bool IsOpen(Society society, Trait trait)
    {
        return folds.TryGetValue(trait.Id, out bool isFolded) ? !isFolded : Values(society) <= ShortTable;
    }

    private bool IsAnyOpen(Society society)
    {
        return new List<Trait>(society.Traits).Exists(trait => IsOpen(society, trait));
    }

    private void FoldOrUnfoldAll()
    {
        if (Desk.Society is Society society)
        {
            bool fold = IsAnyOpen(society);
            foreach (Trait trait in society.Traits)
            {
                folds[trait.Id] = fold;
            }

            MakeAgain();
        }
    }

    // The columns: the names, one for each party, and "go and vote". The heads and the table have the same, so they stay one under the other.
    private static Grid Columns(Society society)
    {
        Grid table = new Grid();
        table.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(NameWidth)));
        for (int p = 0; p <= society.Parties.Count; p++)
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
        for (int p = 0; p <= society.Parties.Count && !open; p++)
        {
            string party = p < society.Parties.Count ? society.Parties[p].Id : Society.TurnoutKey;
            LeaningMarks marks = new LeaningMarks(trait.Values, value => society.Leanings.Of(NumberTable.Key(party, value.Id))) { Margin = CellMargin(p == society.Parties.Count) };
            marks.PointerPressed += (sender, e) => Toggle(trait.Id, open);
            Put(table, marks, row, p + 1);
        }
    }

    private void Toggle(string traitId, bool isOpen)
    {
        folds[traitId] = isOpen;
        MakeAgain();
    }

    private void AddLine(Grid table, Society society, string shown, string who, string valueId, bool indented)
    {
        AddRow(table);
        int row = table.RowDefinitions.Count - 1;
        TextBlock name = new TextBlock
        {
            Text = shown, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(indented ? 16 : 0, 0, 6, 0),
            TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = indented ? FontWeight.Normal : FontWeight.SemiBold,
        };
        ToolTip.SetTip(name, shown);
        Put(table, name, row, 0);
        for (int p = 0; p <= society.Parties.Count; p++)
        {
            Party? party = p < society.Parties.Count ? society.Parties[p] : null;
            string key = NumberTable.Key(party?.Id ?? Society.TurnoutKey, valueId);
            LeaningCell cell = new LeaningCell("Leaning:" + key, society.Leanings.Of(key), who, party?.Name ?? "",
                value => Desk.Try(now => now with { Leanings = now.Leanings.With(key, value) }),
                value => Desk.Change(party == null ? "Change who goes and votes" : "Change who likes " + party.Name, now => now with { Leanings = now.Leanings.With(key, value) }))
            {
                Margin = CellMargin(party == null),
            };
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
        content.Children.Add(ColumnWords(party.Name, isUpright));
        content.Children.Add(new Border { Height = 6, CornerRadius = new CornerRadius(2), Background = ColourButton.BrushOf(party.Colour) });
        Button button = new Button
        {
            Name = "Party:" + party.Id, Content = content, Classes = { "icon" }, Padding = new Thickness(1, 2), VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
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
            new TextField("PartyName", party.Name, text => Desk.ChangeParty(party.Id, "Rename party", now => now with { Name = text })) { Width = 220 },
            MoveButton(party.Id, "Previous", "Move to the left", -1, index > 0), MoveButton(party.Id, "Next", "Move to the right", 1, index < society.Parties.Count - 1),
            Push("Remove", () => Desk.Change("Remove party", now => SocietyEditing.WithoutParty(now, party.Id)))));
        settings.Children.Add(Line(YearLine(party, "Founded in", "PartyFrom", party.From, society.Start, (now, year) => now with { From = year }),
            YearLine(party, "Dissolved in", "PartyUntil", party.Until, society.End, (now, year) => now with { Until = year })));
        return new Border { Classes = { "card" }, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8), Child = settings };
    }

    private Button MoveButton(string partyId, string icon, string tip, int by, bool canMove)
    {
        Button button = UiIcon.ButtonWith(icon, tip);
        button.IsEnabled = canMove;
        button.Click += (sender, e) => Move(partyId, by);
        return button;
    }

    // "[x] Founded in [1950]": without the tick, the party is there from the start (or to the end).
    private WrapPanel YearLine(Party party, string words, string name, double? year, double usual, Func<Party, double?, Party> with)
    {
        CheckBox tick = new CheckBox { Content = words, IsChecked = year != null };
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
