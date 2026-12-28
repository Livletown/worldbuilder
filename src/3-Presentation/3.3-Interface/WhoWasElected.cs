// WhoWasElected.cs (subset 3.3 Interface)
//
// WHAT: under the results of an election, what the elected people are. For an
// assembly, one bar for each trait: how many are nobles, how many Catholics. For one
// seat, a sentence: "Order: Nobles, Age: 60 and over, Region: North."
//
// WHY: an assembly seldom looks like its country, and a rule on who can be elected
// only means something when its effect is seen.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the elected people are (see the file header).</summary>
internal sealed class WhoWasElected : StackPanel
{
    private const int ShownAtFirst = 5;  // traits, before "Show the others"
    private readonly Society society;
    private readonly ElectionOutcome outcome;

    /// <summary>Creates the part; it stays empty when the people have no traits.</summary>
    /// <param name="society">The country.</param>
    /// <param name="outcome">The election.</param>
    public WhoWasElected(Society society, ElectionOutcome outcome)
    {
        this.society = society;
        this.outcome = outcome;
        Spacing = 4;
        Margin = new Thickness(0, 6, 0, 0);
        bool hasTraits = new List<Trait>(society.Traits).Exists(trait => trait.Values.Count > 0);
        if (!hasTraits || outcome.Elected.Count == 0)
        {
            return;
        }

        bool byLot = outcome.Law.System == VotingSystem.ByLot;
        Control title = InfoButton.Beside(new TextBlock { Text = "Who was elected", Classes = { "heading" } },
            (byLot ? "One person is drawn for each seat, among those who can vote.\n\n" : "One person is drawn for each seat, among those who can be elected and who like the party that won it.\n\n")
            + "One bar for each trait: point at a colour to read it. To change them, use " + (byLot ? "Who can vote" : "Who can be elected") + " in the page Elections.");
        Children.Add(title);
        if (outcome.RenewsOnlyAPart)
        {
            int renewed = 0;
            foreach (ElectedGroup group in outcome.Elected)
            {
                renewed += group.Count;
            }

            Children.Add(new TextBlock { Name = "OnlyRenewed", Text = "Only the " + NumberField.Write(renewed) + " seats renewed this time.", FontSize = 12, TextWrapping = TextWrapping.Wrap });
        }

        if (outcome.NobodyCouldSit)
        {
            Children.Add(new TextBlock { Name = "NobodyCouldSit", Text = "Nobody in the country could be elected under this law, so the seats went to any grown person.", TextWrapping = TextWrapping.Wrap });
        }

        Children.Add(outcome.Seats == 1 ? new TextBlock { Name = "ElectedPerson", Text = OnePerson(), TextWrapping = TextWrapping.Wrap } : Bars(false));
    }

    private string OnePerson()
    {
        List<string> words = new List<string>();
        for (int t = 0; t < society.Traits.Count; t++)
        {
            Trait trait = society.Traits[t];
            if (trait.Values.Count > 0)
            {
                words.Add(trait.Name + ": " + trait.Values[outcome.Elected[0].Values[t]].Name);
            }
        }

        return string.Join(", ", words) + ".";
    }

    private Control Bars(bool all)
    {
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        bool someAreHidden = false;
        for (int t = 0; t < society.Traits.Count; t++)
        {
            Trait trait = society.Traits[t];
            if (trait.Values.Count == 0)
            {
                continue;
            }

            if (!all && table.RowDefinitions.Count == ShownAtFirst)
            {
                someAreHidden = true;
                continue;
            }

            double[] counts = new double[trait.Values.Count];
            foreach (ElectedGroup group in outcome.Elected)
            {
                counts[group.Values[t]] += group.Count;
            }

            TextBlock name = new TextBlock { Text = trait.Name, Margin = new Thickness(0, 0, 12, 0), MaxWidth = 150, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            StackPanel line = new StackPanel { Margin = new Thickness(0, 3, 0, 3), Spacing = 1 };
            line.Children.Add(new ShareBar(trait.Values, counts));
            line.Children.Add(new TextBlock { Text = InWords(trait, counts), FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = 0.8 });
            table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(name, table.RowDefinitions.Count - 1);
            Grid.SetRow(line, table.RowDefinitions.Count - 1);
            Grid.SetColumn(line, 1);
            table.Children.Add(name);
            table.Children.Add(line);
        }

        return !someAreHidden ? table : WithTheOthers(table);
    }

    private StackPanel WithTheOthers(Grid table)
    {
        Button others = new Button { Name = "OtherTraits", Content = "Show the others", Classes = { "link" } };
        StackPanel both = new StackPanel { Children = { table, others } };
        others.Click += (sender, e) => Children[Children.IndexOf(both)] = Bars(true);
        return both;
    }

    // The three largest: "Nobles 62 %, Priests 30 %, Burghers 8 %".
    private static string InWords(Trait trait, double[] counts)
    {
        const int MostNamed = 3;
        double all = 0;
        List<int> order = new List<int>();
        for (int value = 0; value < counts.Length; value++)
        {
            all += counts[value];
            if (counts[value] > 0)
            {
                order.Add(value);
            }
        }

        order.Sort((a, b) => counts[a] != counts[b] ? counts[b].CompareTo(counts[a]) : a.CompareTo(b));
        List<string> words = order.GetRange(0, Math.Min(MostNamed, order.Count)).ConvertAll(value => trait.Values[value].Name + " " + OutcomeWords.Percent(counts[value] / all));
        return string.Join(", ", words);
    }
}
