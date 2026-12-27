// ElectionsPeopleTrait.cs (subset 3.3 Interface)
//
// WHAT: another part of the ElectionsPeople class ("partial class"): the settings
// of the unfolded trait: its values and their shares at the start, whether it
// changes, and the table of the chances to change (a Markov matrix).
//
// WHY THE TABLE SHOWS WHO STAYS: the chances of a row must add up to 100. Only
// the changes are typed; those who stay are what is left, worked out at once, so
// the table can never be wrong.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The settings of a trait (see the file header).</summary>
internal sealed partial class ElectionsPeople
{
    // Shares or chances that vary with another trait: for which of its values the table is shown ("": the first one).
    private string givenStart = "";
    private string givenMove = "";

    private Control TraitSettings(Society society, Trait trait)
    {
        StackPanel settings = new StackPanel { Spacing = 4, Margin = new Thickness(18, 0, 0, 4) };
        settings.Children.Add(Line(Word("Name"), new TextField("Name:" + trait.Id, trait.Name, text => Desk.ChangeTrait(trait.Id, "Rename trait", now => now with { Name = text })) { Width = 180 },
            Cross("Remove this trait", () => Desk.Change("Remove trait", now => SocietyEditing.WithoutTrait(now, trait.Id)))));
        settings.Children.Add(ValuesTable(society, trait));
        settings.Children.Add(Push("+ Add a value", () => AddValue(trait.Id)));
        settings.Children.Add(ChangeChoice(trait));
        if (trait.Change == TraitChange.ByChance)
        {
            AddMoves(settings, society, trait);
        }

        return settings;
    }

    // The values: colour, name, share at the start, years (for ages), remove.
    private Control ValuesTable(Society society, Trait trait)
    {
        bool ages = trait.Change == TraitChange.Ages;
        Trait? with = society.FindTrait(trait.StartsVaryWith);
        string given = GivenShown(with, givenStart);
        StackPanel rows = new StackPanel { Spacing = 0 };
        if (society.Traits.Count > 1)
        {
            Predicate<Trait> goesRound = other => SocietyEditing.StartsGoRound(society.Traits, trait, other.Id);
            rows.Children.Add(VaryLine(society, trait, "Shares at the start", with, goesRound, given, chosen => givenStart = chosen,
                other => Desk.ChangeTrait(trait.Id, "Change what shares vary with", now => SocietyEditing.StartsVaryingWith(now, other))));
        }

        double sum = 0;
        foreach (TraitValue value in trait.Values)
        {
            string key = NumberTable.Key(given, value.Id);
            sum += Math.Max(0, trait.Starts.Of(key));
            WrapPanel row = Line(
                new ColourButton(value.Colour, value.Name, colour => ChangeValue(trait.Id, value.Id, "Change colour", now => now with { Colour = colour })),
                new TextField("Value:" + value.Id, value.Name, text => ChangeValue(trait.Id, value.Id, "Rename value", now => now with { Name = text })) { Width = 130 },
                new NumberField("Share:" + key, trait.Starts.Of(key), 0, 1e9, share => Desk.ChangeTrait(trait.Id, "Change shares", now => now with { Starts = now.Starts.With(key, share) }), false, 56),
                Word("%"));
            if (ages)
            {
                row.Children.Add(YearsBox(trait, value));
            }

            if (trait.Values.Count > 1)
            {
                row.Children.Add(Cross("Remove " + value.Name, () => Desk.Change("Remove value", now => SocietyEditing.WithoutValue(now, trait.Id, value.Id))));
            }

            rows.Children.Add(row);
        }

        if (Math.Abs(sum - 100) > 0.05)
        {
            rows.Children.Add(Remark("Together " + NumberField.Write(sum) + " %: they are used in proportion, so " + NumberField.Write(sum) + " counts as everybody."));
        }

        return rows;
    }

    // "for 18 years", or "until the end" for the last age.
    private Control YearsBox(Trait trait, TraitValue value)
    {
        if (ReferenceEquals(value, trait.Values[^1]))
        {
            return Line(Word("then about"), Years(trait, value), Word("years, until death"));
        }

        return Line(Word("lasts"), Years(trait, value), Word("years"));
    }

    private NumberField Years(Trait trait, TraitValue value)
    {
        return new NumberField("Years:" + value.Id, value.Years, 0.1, 10_000, years => ChangeValue(trait.Id, value.Id, "Change years", now => now with { Years = years }), false, 48);
    }

    // "Shares at the start [are the same for everybody / vary with Region], shown for [North]".
    private WrapPanel VaryLine(Society society, Trait trait, string what, Trait? with, Predicate<Trait> impossible, string given, Action<string> show, Action<Trait?> change)
    {
        List<Trait> others = new List<Trait>(society.Traits);
        others.RemoveAll(one => one.Id == trait.Id || one.Values.Count == 0 || (impossible(one) && one.Id != with?.Id));
        List<string> names = new List<string> { "the same for everybody" };
        names.AddRange(others.ConvertAll(one => "different by " + one.Name));
        ComboBox box = new ComboBox { Name = "Vary:" + what, ItemsSource = names, SelectedIndex = 1 + others.FindIndex(one => one.Id == with?.Id), MinHeight = 28 };
        box.SelectionChanged += (sender, e) =>
        {
            show("");
            change(box.SelectedIndex <= 0 ? null : others[box.SelectedIndex - 1]);
        };
        WrapPanel line = Line(Word(what + ":"), box);
        if (with != null)
        {
            ComboBox which = new ComboBox { Name = "Given:" + what, ItemsSource = new List<TraitValue>(with.Values).ConvertAll(one => one.Name), SelectedIndex = with.IndexOf(given), MinHeight = 28 };
            which.SelectionChanged += (sender, e) =>
            {
                show(with.Values[Math.Max(0, which.SelectedIndex)].Id);
                MakeAgain();
            };
            line.Children.Add(Word("Shown for"));
            line.Children.Add(which);
        }

        return line;
    }

    // The value whose table is shown: the one chosen, or the first one; "" when nothing varies.
    private static string GivenShown(Trait? with, string chosen)
    {
        if (with == null || with.Values.Count == 0)
        {
            return "";
        }

        return with.FindValue(chosen)?.Id ?? with.Values[0].Id;
    }

    private Control ChangeChoice(Trait trait)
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
    private void AddMoves(StackPanel settings, Society society, Trait trait)
    {
        Trait? with = society.FindTrait(trait.MovesVaryWith);
        string given = GivenShown(with, givenMove);
        string cycle = society.CycleYears == 1 ? "one year" : NumberField.Write(society.CycleYears) + " years";
        settings.Children.Add(Heading("Out of 100 people, how many change in " + cycle, "Each line is a group of people as they are now, each column what they become. "
            + "Example: 2 in the line Believers and the column Not religious means that 2 believers out of 100 lose their faith in one cycle.\n\n"
            + "Over a long time, the shares of the people settle where these chances balance each other."));
        if (society.Traits.Count > 1)
        {
            settings.Children.Add(VaryLine(society, trait, "Chances", with, _ => false, given, chosen => givenMove = chosen,
                other => Desk.ChangeTrait(trait.Id, "Change what chances vary with", now => SocietyEditing.MovesVaryingWith(now, other))));
        }

        settings.Children.Add(Wide(MovesTable(trait, given)));
        SliderRow pull = new SliderRow("Follow others", 0, 100, 5, value => value + " %") { Value = trait.Pull };
        Follow(pull, "Change pull of the crowd", (now, value) => now.FindTrait(trait.Id) is Trait fresh ? SocietyEditing.WithTrait(now, fresh with { Pull = value }) : now);
        settings.Children.Add(InfoButton.Beside(new Border { Width = 330, Child = pull }, "0 %: the chances are always the ones of the table. 100 %: people move towards a value in proportion to how many already have it, "
            + "so a large religion attracts more, and a small one may vanish."));
    }

    private Control MovesTable(Trait trait, string given)
    {
        int count = trait.Values.Count;
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto" + string.Concat(System.Linq.Enumerable.Repeat(",Auto", count))), HorizontalAlignment = HorizontalAlignment.Left };
        for (int row = 0; row <= count; row++)
        {
            table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        for (int i = 0; i < count; i++)
        {
            Put(table, new TextBlock { Text = "→ " + trait.Values[i].Name, FontSize = 12, MaxWidth = 90, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(4, 0) }, 0, i + 1);
            Put(table, new TextBlock { Text = trait.Values[i].Name, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }, i + 1, 0);
            double stay = 100;
            for (int j = 0; j < count; j++)
            {
                if (i != j)
                {
                    string key = NumberTable.Key(given, trait.Values[i].Id, trait.Values[j].Id);
                    stay -= trait.Moves.Of(key);
                    Put(table, new NumberField("Move:" + key, trait.Moves.Of(key), 0, 100, chance => Desk.ChangeTrait(trait.Id, "Change chances", now => now with { Moves = now.Moves.With(key, chance) }), false, 60)
                    {
                        Margin = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Center,
                    }, i + 1, j + 1);
                }
            }

            TextBlock staying = new TextBlock { Text = NumberField.Write(Math.Max(0, stay)) + " stay", FontSize = 12, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Put(table, staying, i + 1, i + 1);
        }

        return table;
    }

    private static void Put(Grid table, Control control, int row, int column)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        table.Children.Add(control);
    }

    private void AddValue(string traitId)
    {
        Desk.ChangeTrait(traitId, "Add value", now =>
        {
            string name = FreeName("New value", new List<TraitValue>(now.Values).ConvertAll(one => one.Name));
            TraitValue added = new TraitValue(SocietyBook.NewId("tv"), name) { Colour = ElectionColours.At(now.Values.Count) };
            return now with { Values = new List<TraitValue>(now.Values) { added } };
        });
    }

    private void ChangeValue(string traitId, string valueId, string name, Func<TraitValue, TraitValue> change)
    {
        Desk.ChangeTrait(traitId, name, now => now with { Values = new List<TraitValue>(now.Values).ConvertAll(one => one.Id == valueId ? change(one) : one) });
    }
}
