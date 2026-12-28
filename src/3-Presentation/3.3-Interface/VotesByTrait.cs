// VotesByTrait.cs (subset 3.3 Interface)
//
// WHAT: who voted what in one election: for the trait chosen, one bar for each of
// its values, cut into the colours of the parties.
//
// WHY ONE TRAIT AT A TIME when there are many: fifteen traits make sixty bars, and
// most say nothing. The list begins with the trait that divides the voters most
// (TraitVotes.Division), and that one is shown first. A country with few values
// shows all of them at once.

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

/// <summary>The votes of each kind of people (see the file header).</summary>
internal sealed class VotesByTrait : StackPanel
{
    /// <summary>The choice "every trait".</summary>
    public const string Everything = "*";

    private const int FewBars = 14;  // up to that many, every trait is shown at first
    private readonly Society society;
    private readonly ElectionOutcome outcome;
    private readonly List<TraitVotes> traits;
    private readonly ContentControl bars = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };

    /// <summary>Creates the part.</summary>
    /// <param name="society">The country.</param>
    /// <param name="outcome">The election.</param>
    /// <param name="shown">The trait chosen before, or <see cref="Everything"/>; null for the usual choice.</param>
    /// <param name="chosen">Called when the user chooses another one.</param>
    public VotesByTrait(Society society, ElectionOutcome outcome, string? shown, Action<string> chosen)
    {
        this.society = society;
        this.outcome = outcome;
        Spacing = 4;
        Margin = new Thickness(0, 6, 0, 0);
        traits = new List<TraitVotes>(outcome.ByTrait).FindAll(trait => society.FindTrait(trait.TraitId) is Trait known && known.Values.Count > 0);
        if (outcome.Voted <= 0 || traits.Count == 0)
        {
            return;
        }

        // The traits that divide most come first; "every trait" is the last choice.
        List<string> keys = traits.OrderByDescending(trait => trait.Division()).Select(trait => trait.TraitId).ToList();
        List<string> names = keys.ConvertAll(id => society.FindTrait(id)!.Name);
        keys.Add(Everything);
        names.Add("every trait");
        int count = traits.Sum(trait => trait.Votes.Count);
        string first = shown != null && keys.Contains(shown) ? shown : count <= FewBars ? Everything : keys[0];
        ComboBox box = new ComboBox { Name = "VotesBy", ItemsSource = names, SelectedIndex = keys.IndexOf(first), MinHeight = 26, VerticalAlignment = VerticalAlignment.Center };
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                chosen(keys[box.SelectedIndex]);
                Show(keys[box.SelectedIndex]);
            }
        };
        StackPanel title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        title.Children.Add(new TextBlock { Text = "Who voted what, by", Classes = { "heading" }, VerticalAlignment = VerticalAlignment.Center });
        title.Children.Add(box);
        title.Children.Add(new InfoButton("One bar for each kind of people, cut into the parties they voted for: point at a colour to read its party and share. At the right, their part of all the votes.\n\n"
            + "In the list, the traits that divide the voters most come first."));
        Children.Add(title);
        Children.Add(bars);
        Show(first);
    }

    private void Show(string shown)
    {
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        List<TraitValue> parties = new List<Party>(society.Parties).ConvertAll(party => new TraitValue(party.Id, party.BothNames) { Colour = party.Colour });
        foreach (TraitVotes trait in traits)
        {
            if (shown != Everything && trait.TraitId != shown)
            {
                continue;
            }

            Trait about = society.FindTrait(trait.TraitId)!;
            if (shown == Everything)
            {
                AddRow(table, new TextBlock { Text = about.Name, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 4, 0, 0) }, null, null);
            }

            for (int value = 0; value < about.Values.Count; value++)
            {
                double[] votes = new List<double>(trait.Votes[value]).ToArray();
                double all = votes.Sum();
                TextBlock name = new TextBlock { Text = about.Values[value].Name, Margin = new Thickness(shown == Everything ? 10 : 0, 0, 12, 0), MaxWidth = 150, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                Control bar = all > 0 ? new ShareBar(parties, votes) : new TextBlock { Text = "nobody voted", FontSize = 12, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center };
                AddRow(table, name, bar, new TextBlock { Text = OutcomeWords.Percent(all / outcome.Voted), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) });
            }
        }

        bars.Content = table;
    }

    private static void AddRow(Grid table, Control name, Control? bar, Control? part)
    {
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto) { MinHeight = 21 });
        Control?[] cells = { name, bar, part };
        for (int column = 0; column < cells.Length; column++)
        {
            if (cells[column] is Control cell)
            {
                Grid.SetRow(cell, table.RowDefinitions.Count - 1);
                Grid.SetColumn(cell, column);
                table.Children.Add(cell);
            }
        }
    }
}
