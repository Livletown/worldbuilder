// RegionResults.cs (subset 3.3 Interface)
//
// WHAT: part of the result of an election (OutcomeView.cs): what each region gave,
// when the law counts seats or electors by region: a small card for each, with its
// number of seats and a bar in the colours of the parties that won them.
//
// WHY CARDS AND NOT A TABLE: fifty states in one column would be a page to scroll;
// side by side, they are seen at once, the largest first.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The seats of each region (see the file header).</summary>
internal sealed class RegionResults : UserControl
{
    private const double CardWidth = 158;

    /// <summary>Creates the cards.</summary>
    /// <param name="society">The country.</param>
    /// <param name="outcome">The result; its law counts by region.</param>
    public RegionResults(Society society, ElectionOutcome outcome)
    {
        Trait? trait = society.FindTrait(outcome.Law.SeatsByTrait);
        if (trait == null || outcome.Regions.Count == 0)
        {
            return;
        }

        bool electors = outcome.Law.System == VotingSystem.Electors;
        StackPanel content = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4, 0, 0) };
        content.Children.Add(new TextBlock { Text = (electors ? "Electors: " : outcome.RenewsOnlyAPart ? "Seats renewed: " : "Seats: ") + trait.Name, FontSize = 12, Opacity = 0.8 });
        WrapPanel cards = new WrapPanel();
        List<RegionScore> regions = new List<RegionScore>(outcome.Regions);
        regions.Sort((a, b) => Sum(b) != Sum(a) ? Sum(b).CompareTo(Sum(a)) : string.CompareOrdinal(NameOf(trait, a), NameOf(trait, b)));
        foreach (RegionScore region in regions)
        {
            cards.Children.Add(Card(society, NameOf(trait, region), region));
        }

        content.Children.Add(cards);
        Content = content;
    }

    private static string NameOf(Trait trait, RegionScore region)
    {
        return trait.FindValue(region.ValueId)?.Name ?? "";
    }

    private static int Sum(RegionScore region)
    {
        int sum = 0;
        foreach (int seats in region.Seats)
        {
            sum += seats;
        }

        return sum;
    }

    // "Ohio 18 ▬▬▬▬", and who won what when the mouse is over it.
    private static Grid Card(Society society, string name, RegionScore region)
    {
        Grid card = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,40"), Width = CardWidth, Margin = new Thickness(0, 1, 14, 1), Background = Brushes.Transparent };
        TextBlock title = new TextBlock { Text = name, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis };
        TextBlock seats = new TextBlock { Text = NumberField.Write(Sum(region)), FontSize = 12, Margin = new Thickness(6, 0) };
        List<TraitValue> colours = new List<TraitValue>();
        List<double> shares = new List<double>();
        List<string> words = new List<string>();
        for (int p = 0; p < region.Seats.Count; p++)
        {
            if (region.Seats[p] > 0)
            {
                Party party = society.Parties[p];
                colours.Add(new TraitValue(party.Id, party.Name) { Colour = party.Colour });
                shares.Add(region.Seats[p]);
                words.Add(party.Name + " " + region.Seats[p]);
            }
        }

        Control bar = shares.Count == 0 ? new TextBlock { Text = "–", FontSize = 12 } : new ShareBar(colours, shares.ToArray()) { MinWidth = 0 };
        Control[] parts = { title, seats, bar };
        for (int i = 0; i < parts.Length; i++)
        {
            Grid.SetColumn(parts[i], i);
            card.Children.Add(parts[i]);
        }

        ToolTip.SetTip(card, name + ": " + (words.Count == 0 ? "nothing at stake" : string.Join(", ", words)));
        return card;
    }
}
