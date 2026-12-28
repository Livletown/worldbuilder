// ElectionsParties.cs (subset 3.3 Interface)
//
// WHAT: the page "Parties" of the Elections window: one table. A column for each
// party and one for the wish to vote; a line for everybody and one for each
// value of each trait. Each box says how much those people like that party
// (LeaningCell.cs). A click on a party's name shows its settings under the table
// (ElectionsPartiesOne.cs).
// The table itself is drawn in ElectionsPartiesTable.cs.
//
// WITH MANY TRAITS (fifteen, with sixty values) the table would be endless: each
// trait then folds into one line that still shows where its values stand
// (LeaningMarks.cs), a search box finds a value by a few letters, and the names of
// the parties stay in view. With many parties the columns get narrower.
//
// WITH HUNDREDS OF PARTIES in the whole history, only those of the year of the
// election looked at (at the right) have a column; the table follows it. The others
// are in the Parties window, one click away.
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
internal sealed partial class ElectionsParties : ElectionsPage
{
    private const double NameWidth = 134;     // the first column
    private const int ShortTable = 18;        // up to that many values, the table begins unfolded and needs no search box
    private const int WideColumns = 5;        // up to that many parties, their names are written from left to right
    private readonly Dictionary<string, bool> folds = new Dictionary<string, bool>(StringComparer.Ordinal);  // what the user folded (true) or unfolded
    private readonly TextBox find = new TextBox { Name = "FindTrait", PlaceholderText = "Find", Width = 110, MinHeight = 26, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button foldAll = new Button { Name = "FoldAll", VerticalAlignment = VerticalAlignment.Center };
    private static readonly IReadOnlyList<DatedSettings> NoYears = new List<DatedSettings>();
    private readonly List<Action<NumberTable>> followers = new List<Action<NumberTable>>();  // each shows again one box, or the marks of one folded trait
    private string? openParty;  // the party whose settings are shown under the table
    private List<Party> shown = new List<Party>();  // the parties that have a column

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsParties(ElectionDesk desk)
        : base(desk)
    {
        ChangesWithTime = true;
        find.TextChanged += (sender, e) => MakeAgain();
        foldAll.Click += (sender, e) => FoldOrUnfoldAll();
        Control heading = Heading("Who likes which party", "Click or drag in a box: to the right, these people like the party; to the left, they do not. The arrow keys work too.\n\n"
            + "What a person feels is the sum of the lines they belong to: a young worker has the line Everybody, the line Young and the line Workers. "
            + "The first line is how popular a party is with everybody.\n\nA folded trait shows a small mark for each of its values: green at the right for those who like the party, red at the left for those who do not. Click on it to unfold it.\n\n"
            + "The column Go and vote says who takes part more often than others.\n\nClick on a party's name to change its name, its colour, its years or its place. The parties sit in parliament in this order, from left to right.\n\nPeople may come to like other parties: + Year gives them other likings later. A pale box is not set in the year shown; a right click on a box sets it there as it is, or takes it back. The tick box of a line does the same for the whole line.");
        StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        right.Children.Add(find);
        right.Children.Add(foldAll);
        DockPanel.SetDock(right, Dock.Right);
        DockPanel line = new DockPanel { Margin = new Thickness(2, 6, 14, 0) };
        line.Children.Add(right);
        line.Children.Add(heading);
        Tools.Content = line;
    }

    /// <summary>Raised when the user wants to see everything about a party, or all the parties (null), in the Parties window.</summary>
    public event EventHandler<string?>? PartyRequested;

    /// <summary>The names over the columns (for tests).</summary>
    internal List<string> ColumnNames
    {
        get { return shown.ConvertAll(party => party.NameInShort); }
    }

    /// <summary>Shows the country as it is now. A leaning only changes its box: a table of 1,000 boxes is long to make again.</summary>
    public override void Refresh()
    {
        base.Refresh();
        if (Shown is Society society)
        {
            followers.ForEach(show => show(society.Leanings));
        }
    }

    /// <summary>The page is made again when anything but the leanings has changed.</summary>
    /// <returns>The country without its leanings, and which parties have a column.</returns>
    protected override object? MadeFrom()
    {
        if (Desk.Society is not Society society)
        {
            return null;
        }

        string years = string.Join(" ", new List<DatedSettings>(society.Dated).ConvertAll(one => NumberField.Write(one.Year))) + " / " + Desk.SettingsYear;
        return (society with { Leanings = NumberTable.Empty, Dated = NoYears }, years, string.Join(" ", PartiesToShow(society).ConvertAll(party => party.Id)), YearShown(society));
    }

    // The year whose settings are shown, or that of the election looked at; before the first history, the end.
    private double YearShown(Society society)
    {
        return Desk.SettingsYear ?? Desk.Year ?? society.End;
    }

    // The parties of that year, and the one being edited: it must not vanish while its years are typed.
    private List<Party> PartiesToShow(Society society)
    {
        double year = YearShown(society);
        return new List<Party>(society.Parties).FindAll(party => party.ExistsAt(year) || party.Id == openParty);
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        followers.Clear();
        shown = PartiesToShow(society);
        bool isLong = Values(society) > ShortTable;
        find.IsVisible = isLong;
        foldAll.Content = IsAnyOpen(society) ? "Fold all" : "Unfold all";
        LeastWidth = NameWidth + ((shown.Count + 1) * (LeaningCell.LeastWidth + 2)) + 40;

        Grid table = Columns();
        string letters = isLong ? (find.Text ?? "").Trim() : "";
        foldAll.IsVisible = isLong && letters.Length == 0;  // while searching, all that is found is unfolded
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
        shown = PartiesToShow(society);
        Grid heads = Columns();
        AddRow(heads);
        Button add = Push("+ Add a party", AddParty);
        add.VerticalAlignment = VerticalAlignment.Bottom;
        add.Margin = new Thickness(0, 0, 0, 4);
        Put(heads, add, 0, 0);
        bool isUpright = shown.Count > WideColumns;
        for (int p = 0; p < shown.Count; p++)
        {
            Put(heads, PartyName(shown[p], isUpright), 0, p + 1);
        }

        Control vote = ColumnWords("Go and vote", isUpright);
        vote.VerticalAlignment = VerticalAlignment.Bottom;
        vote.Margin = new Thickness(isUpright ? 10 : 0, 0, 0, 12);
        Put(heads, vote, 0, shown.Count + 1);
        StackPanel top = new StackPanel { Spacing = 2 };
        top.Children.Add(WhichParties(society));
        top.Children.Add(heads);
        return top;
    }

    // "4 parties in 1965, 9 at other times   [All parties...]"
    private WrapPanel WhichParties(Society society)
    {
        int others = society.Parties.Count - shown.Count;
        Button all = Push("All parties...", () => PartyRequested?.Invoke(this, null));
        all.Name = "AllParties";
        ToolTip.SetTip(all, "Every party of every country in one list: found, split, merge, dissolve");
        return others == 0
            ? Line(all)
            : Line(new TextBlock { Name = "WhichParties", Text = CountWords.Of(shown.Count, "party") + " in " + NumberField.Write(YearShown(society)) + ", " + others + " at other times" }, all,
                new InfoButton("The table shows the parties that exist in the year of the election at the right. Go to another election there, and the table follows. When you have chosen a year for the settings, it shows the parties of that year."));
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
}
