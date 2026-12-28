// ElectionsChanges.cs (subset 3.3 Interface)
//
// WHAT: the page "Changes" of the Elections window: for one trait at a time, how
// people pass from one value to another at each cycle (Protestants who become
// Catholics), as a table of chances (a Markov matrix); and under it, what the
// people have become by the end of the history.
//
// WHY A PAGE OF ITS OWN: this is what makes the people of 2000 other than those of
// 1900, so it is the heart of the simulator (the project owner's request). It was
// inside the settings of a trait, where nobody found it.
//
// WHY THE TABLE SHOWS WHO STAYS: the chances of a row must add up to 100. Only
// the changes are typed; those who stay are what is left, worked out at once, so
// the table can never be wrong.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>How people change (see the file header).</summary>
internal sealed class ElectionsChanges : ElectionsTraitPage
{
    private readonly ContentControl becomes = new ContentControl();  // filled again after each run, without the rest of the page
    private string? openTrait;
    private string givenMove = "";  // chances that vary with another trait: for which of its values the table is shown

    /// <summary>Creates the page.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    public ElectionsChanges(ElectionDesk desk)
        : base(desk)
    {
        ChangesWithTime = true;
        desk.HistoryChanged += (sender, e) => ShowBecomes();
    }

    /// <summary>Raised with a trait when the user wants to see it on the chart.</summary>
    public event EventHandler<string>? ChartRequested;

    /// <summary>Shows how one trait changes.</summary>
    /// <param name="traitId">The trait.</param>
    public void Open(string traitId)
    {
        openTrait = traitId;
        givenMove = "";
        MakeAgain();
    }

    // The trait shown: the one chosen, or else the first one that changes by chance.
    private Trait? TraitShown(Society society)
    {
        return society.FindTrait(openTrait) ?? society.Traits.FirstOrDefault(one => one.Change == TraitChange.ByChance) ?? society.Traits.FirstOrDefault();
    }

    /// <summary>One button for each trait, always in view.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The buttons.</returns>
    protected override Control MakeTop(Society society)
    {
        StackPanel top = new StackPanel { Spacing = 2 };
        top.Children.Add(Heading("How people change", "At each cycle, some people change: a Protestant becomes a Catholic, a farmer becomes a worker. Choose a trait, then say how many people out of 100 pass from each of its values to each other one.\n\n"
            + "Only the people change here. How much they like the parties is set in the page Parties, and what moves the opinion in the page Opinion."));
        WrapPanel buttons = Line();
        Trait? shown = TraitShown(society);
        foreach (Trait trait in society.Traits)
        {
            RadioButton button = new RadioButton { Name = "ChangesOf:" + trait.Id, Content = trait.Name, GroupName = "ChangesOf", IsChecked = trait.Id == shown?.Id, Classes = { "tool" }, Margin = new Thickness(0, 2, 4, 2) };
            ToolTip.SetTip(button, trait.Name + " " + ElectionsPeople.ChangeInWords(trait.Change));
            button.Click += (sender, e) => Open(trait.Id);
            buttons.Children.Add(button);
        }

        top.Children.Add(buttons);
        return top;
    }

    /// <inheritdoc/>
    protected override Control Make(Society society)
    {
        StackPanel page = new StackPanel { Spacing = 6 };
        if (TraitShown(society) is not Trait trait)
        {
            page.Children.Add(Remark("There is no trait yet: add one in the page People."));
            return page;
        }

        page.Children.Add(ChangeChoice(trait));
        if (trait.Change == TraitChange.ByChance)
        {
            AddMoves(page, society, trait);
        }
        else if (trait.Change == TraitChange.Ages)
        {
            AddAges(page, trait);
        }

        if (Desk.SettingsYear != null)
        {
            // The growth of the start is in the page People, among what the country is at first.
            NumberField growth = new NumberField("GrowthThen", society.Growth, -50, 50, value => Desk.ChangeSettings("Change growth", now => now with { Growth = value }), false, 50);
            page.Children.Add(InTime(Line(Word("The country grows by"), growth, Word("% a year")), "", SettingKeys.Growth));
        }

        // The same control is given again: it must first leave the old page.
        (becomes.Parent as Panel)?.Children.Remove(becomes);
        page.Children.Add(becomes);
        ShowBecomes();
        return page;
    }

    private WrapPanel ChangeChoice(Trait trait)
    {
        (TraitChange Change, string Words)[] choices =
        {
            (TraitChange.Never, "Never"), (TraitChange.ByChance, "By chance, at each cycle"), (TraitChange.Ages, "By growing older"),
        };
        WrapPanel line = Line(InfoButton.Line("Do people change?", "Never: people keep it all their life, and children take it from the people around them (a region, a caste).\n\n"
            + "By chance: at each cycle, some people move from one value to another (a religion, a job).\n\n"
            + "By growing older: everybody passes from one value to the next after its number of years, dies after the last one, and is born in the first one (generations). Only one trait can be an age."));
        foreach ((TraitChange change, string words) in choices)
        {
            RadioButton button = new RadioButton { Name = "Change:" + change, Content = words, GroupName = "Change:" + trait.Id, IsChecked = trait.Change == change, MinHeight = 24, Padding = new Thickness(8, 0, 10, 0) };
            button.Click += (sender, e) => Desk.ChangeTrait(trait.Id, "Change how a trait changes", now => now with { Change = change });
            line.Children.Add(button);
        }

        return line;
    }

    // The table of the chances to change, and the pull of the crowd.
    private void AddMoves(StackPanel page, Society society, Trait trait)
    {
        Trait? with = society.FindTrait(trait.MovesVaryWith);
        string given = GivenShown(with, givenMove);
        string cycle = society.CycleYears == 1 ? "one year" : NumberField.Write(society.CycleYears) + " years";
        page.Children.Add(Heading("Out of 100 people, how many change in " + cycle, "Each line is a group of people as they are now, each column what they become. "
            + "Example: 2 in the line Protestant and the column Catholic means that 2 Protestants out of 100 become Catholics in one cycle.\n\n"
            + "Over a long time, the shares of the people settle where these chances balance each other."));
        if (society.Traits.Count > 1)
        {
            page.Children.Add(VaryLine(society, trait, "Chances", with, _ => false, given, chosen => givenMove = chosen,
                other => Desk.Change("Change what chances vary with", now => SocietyEditing.WithMovesVarying(now, trait.Id, other))));
        }

        page.Children.Add(Wide(MovesTable(trait, given, cycle)));
        if (Desk.SettingsYear is double year)
        {
            page.Children.Add(Line(SetHere(KeysOfChances(trait, given)), Word("These chances are set in " + NumberField.Write(year))));
        }

        SliderRow pull = new SliderRow("Follow others", 0, 100, 5, value => value + " %") { Value = trait.Pull };
        FollowInTime(pull, "Change pull of the crowd", (now, value) => now.FindTrait(trait.Id) is Trait fresh ? SocietyEditing.WithTrait(now, fresh with { Pull = value }) : now);
        page.Children.Add(InTime(new Border { Width = 330, Child = pull }, "0 %: the chances are always the ones of the table. 100 %: people move towards a value in proportion to how many already have it, "
            + "so a large religion attracts more, and a small one may vanish.", SettingKeys.OfPull(trait.Id)));
    }

    // The keys of the chances shown, for the box that says whether they are set in the year chosen.
    private static List<string> KeysOfChances(Trait trait, string given)
    {
        List<string> keys = new List<string>();
        foreach (TraitValue from in trait.Values)
        {
            foreach (TraitValue to in trait.Values)
            {
                if (from != to)
                {
                    keys.Add(SettingKeys.OfMove(trait.Id, NumberTable.Key(given, from.Id, to.Id)));
                }
            }
        }

        return keys;
    }

    private void ChangeChance(string traitId, string key, double chance)
    {
        Desk.ChangeSettings("Change chances", now => now.FindTrait(traitId) is Trait fresh ? SocietyEditing.WithTrait(now, fresh with { Moves = fresh.Moves.With(key, chance) }) : now);
    }

    private Grid MovesTable(Trait trait, string given, string cycle)
    {
        int count = trait.Values.Count;
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto" + string.Concat(Enumerable.Repeat(",Auto", count))), HorizontalAlignment = HorizontalAlignment.Left };
        for (int row = 0; row <= count; row++)
        {
            table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        for (int i = 0; i < count; i++)
        {
            TraitValue from = trait.Values[i];
            Put(table, new TextBlock { Text = "→ " + from.Name, FontSize = 12, MaxWidth = 100, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4, 0) }, 0, i + 1);
            Put(table, NameOf(from), i + 1, 0);
            double stay = 100;
            for (int j = 0; j < count; j++)
            {
                if (i != j)
                {
                    string key = NumberTable.Key(given, from.Id, trait.Values[j].Id);
                    stay -= trait.Moves.Of(key);
                    NumberField box = new NumberField("Move:" + key, trait.Moves.Of(key), 0, 100, chance => ChangeChance(trait.Id, key, chance), false, 60)
                    {
                        Opacity = Desk.IsWritten(SettingKeys.OfMove(trait.Id, key)) ? 1 : PaleOpacity,
                        Margin = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Center,
                    };
                    ToolTip.SetTip(box, "Out of 100 people who are " + from.Name + ", how many become " + trait.Values[j].Name + " in " + cycle);
                    Put(table, box, i + 1, j + 1);
                }
            }

            TextBlock staying = new TextBlock { Text = NumberField.Write(Math.Max(0, stay)) + " stay", FontSize = 12, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Put(table, staying, i + 1, i + 1);
        }

        return table;
    }

    // An age: how long it lasts before the next one, or before death.
    private void AddAges(StackPanel page, Trait trait)
    {
        page.Children.Add(Heading("How long each age lasts", "People go down the list, one age after the other. After the last one they die, and as many are born in the first one (more when the country grows)."));
        for (int i = 0; i < trait.Values.Count; i++)
        {
            TraitValue value = trait.Values[i];
            NumberField years = new NumberField("Years:" + value.Id, value.Years, 0.1, 10_000, number => Desk.ChangeTrait(trait.Id, "Change years", now => now with
            {
                Values = new List<TraitValue>(now.Values).ConvertAll(one => one.Id == value.Id ? one with { Years = number } : one),
            }), false, 48);
            Control name = NameOf(value);
            name.Width = 130;
            page.Children.Add(Line(name, years, Word(i == trait.Values.Count - 1 ? "years on average, until death" : "years, then " + trait.Values[i + 1].Name)));
        }
    }

    // What the people were at the start and are at the end, from the last history worked out.
    private void ShowBecomes()
    {
        becomes.Content = null;
        if (Desk.Society is not Society society || TraitShown(society) is not Trait trait || Desk.History is not ElectionHistory history
            || new List<TraitTrack>(history.Traits).Find(one => one.TraitId == trait.Id) is not TraitTrack track || track.Shares[0].Count != trait.Values.Count)
        {
            return;  // no history yet, or one from before a value was added: the next one comes in a moment
        }

        StackPanel whole = new StackPanel { Spacing = 4 };
        whole.Children.Add(Heading("What they become"));
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto"), RowSpacing = 4, Width = 390, HorizontalAlignment = HorizontalAlignment.Left };
        int[] cycles = { 0, history.LastCycle / 2, history.LastCycle };
        for (int i = 0; i < cycles.Length; i++)
        {
            Put(table, new TextBlock { Text = NumberField.Write(Math.Round(history.YearOf(cycles[i]))), Margin = new Thickness(0, 0, 12, 0) }, i, 0);
            Put(table, new ShareBar(trait.Values, track.Shares[cycles[i]].ToArray()) { Height = 14 }, i, 1);
        }

        whole.Children.Add(table);
        WrapPanel words = Line();
        for (int v = 0; v < trait.Values.Count; v++)
        {
            Control name = NameOf(trait.Values[v]);
            words.Children.Add(Line(name, Word(OutcomeWords.Percent(track.Shares[0][v]) + " → " + OutcomeWords.Percent(track.Shares[^1][v]) + "   ")));
        }

        whole.Children.Add(words);
        Button chart = Push("See every year", () => ChartRequested?.Invoke(this, trait.Id));
        chart.Name = "ShowOnChart";
        ToolTip.SetTip(chart, "Shows " + trait.Name + " on the chart, year after year");
        whole.Children.Add(chart);
        becomes.Content = whole;
    }

    // A small square of the value's colour and its name.
    private static StackPanel NameOf(TraitValue value)
    {
        StackPanel name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
        name.Children.Add(new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(2), Background = ColourButton.BrushOf(value.Colour), VerticalAlignment = VerticalAlignment.Center });
        name.Children.Add(new TextBlock { Text = value.Name, VerticalAlignment = VerticalAlignment.Center });
        return name;
    }

    private static void Put(Grid table, Control control, int row, int column)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        table.Children.Add(control);
    }
}
