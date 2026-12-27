// OutcomeView.cs (subset 3.3 Interface)
//
// WHAT: one election: who won in a sentence, the seats as a half circle, and the
// table of the parties (votes, what the polls said, seats, change since the last
// election), then turnout, what had happened since the election before, and who
// voted what: the votes of each kind of people.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The result of an election (see the file header).</summary>
internal sealed class OutcomeView : UserControl
{
    private const double MostBar = 60;       // the length of the bar of 100 %
    private const int MostEvents = 4;
    private readonly ElectionHistory history;
    private readonly ElectionOutcome outcome;
    private readonly ElectionOutcome? before;

    /// <summary>Creates the view.</summary>
    /// <param name="history">The history.</param>
    /// <param name="track">The election's own history.</param>
    /// <param name="index">Which of its outcomes.</param>
    public OutcomeView(ElectionHistory history, ElectionTrack track, int index)
    {
        this.history = history;
        outcome = track.Outcomes[index];
        before = index > 0 ? track.Outcomes[index - 1] : null;
        Headline = OutcomeWords.Of(history, track, index);

        StackPanel content = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 14, 8) };  // room for the scroll bar
        content.Children.Add(new TextBlock { Text = Headline, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold });
        Grid middle = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        Control table = PartyTable();
        if (outcome.Seats > 1)
        {
            middle.Children.Add(new SeatArc(history.Society, outcome) { Width = 214, Height = 116, Margin = new Thickness(0, 4, 14, 0), VerticalAlignment = VerticalAlignment.Top });
        }

        Grid.SetColumn(table, 1);
        middle.Children.Add(table);
        content.Children.Add(middle);
        content.Children.Add(new TextBlock { Text = TurnoutInWords(), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        AddEvents(content);
        AddWhoVotedWhat(content);
        Content = content;
    }

    /// <summary>The sentence at the top.</summary>
    public string Headline { get; }

    private Control PartyTable()
    {
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Left };
        bool manySeats = outcome.Seats > 1;
        AddRow(table, new Control?[] { null, null, null, Head("Votes"), Head("Polls said"), manySeats ? Head("Seats") : null, before != null ? Head("Change") : null });
        List<PartyScore> scores = new List<PartyScore>(outcome.Scores);
        scores.Sort((a, b) => b.Votes.CompareTo(a.Votes));
        foreach (PartyScore score in scores)
        {
            Party? party = history.Society.FindParty(score.PartyId);
            if (party == null)
            {
                continue;
            }

            bool governs = new List<string>(outcome.Government).Contains(party.Id);
            TextBlock name = new TextBlock { Text = party.Name, FontWeight = governs ? FontWeight.SemiBold : FontWeight.Normal, MaxWidth = 130, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(6, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            Border bar = new Border { Width = Math.Max(1, MostBar * score.Share), Height = 8, CornerRadius = new CornerRadius(2), Background = ColourButton.BrushOf(party.Colour), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            AddRow(table, new Control?[]
            {
                ColourButton.Square(party.Colour, 12), name, bar, Number(OutcomeWords.Percent(score.Share)), Number(score.Polled == null ? "–" : OutcomeWords.Percent(score.Polled.Value)),
                manySeats ? Number(score.Seats.ToString(System.Globalization.CultureInfo.InvariantCulture)) : null, before != null ? Number(ChangeInWords(score, manySeats)) : null,
            });
        }

        return table;
    }

    // Since the election before: seats, or points when there is one seat.
    private string ChangeInWords(PartyScore score, bool manySeats)
    {
        PartyScore? old = before!.ScoreOf(score.PartyId);
        if (old == null)
        {
            return "new";
        }

        double change = manySeats ? score.Seats - old.Seats : Math.Round((score.Share - old.Share) * 100, 1);
        string size = Math.Abs(change).ToString(manySeats ? "0" : "0.0", System.Globalization.CultureInfo.InvariantCulture);
        return change == 0 ? "=" : (change > 0 ? "+" : "−") + size;
    }

    private static TextBlock Head(string text)
    {
        return new TextBlock { Text = text, FontSize = 12, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12, 0, 0, 2) };
    }

    private static TextBlock Number(string text)
    {
        return new TextBlock { Text = text, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
    }

    private static void AddRow(Grid table, Control?[] cells)
    {
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto) { MinHeight = 21 });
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

    private string TurnoutInWords()
    {
        double can = outcome.People <= 0 ? 0 : outcome.CouldVote / outcome.People;
        double did = outcome.CouldVote <= 0 ? 0 : outcome.Voted / outcome.CouldVote;
        return NumberField.Write(Math.Round(outcome.Voted)) + " people voted: " + OutcomeWords.Percent(did) + " of those who could, who were " + OutcomeWords.Percent(can) + " of the country.";
    }

    // For each trait, one bar for each of its values: how these people shared their votes.
    private void AddWhoVotedWhat(StackPanel content)
    {
        if (outcome.Voted <= 0 || outcome.ByTrait.Count == 0)
        {
            return;
        }

        List<TraitValue> parties = new List<Party>(history.Society.Parties).ConvertAll(party => new TraitValue(party.Id, party.Name) { Colour = party.Colour });
        content.Children.Add(new TextBlock { Text = "Who voted what", Classes = { "heading" }, Margin = new Thickness(0, 6, 0, 0) });
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        foreach (TraitVotes trait in outcome.ByTrait)
        {
            Trait? about = history.Society.FindTrait(trait.TraitId);
            if (about == null || about.Values.Count == 0)
            {
                continue;
            }

            AddRow(table, new Control?[] { new TextBlock { Text = about.Name, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 4, 0, 0) } });
            for (int value = 0; value < about.Values.Count; value++)
            {
                double[] votes = new List<double>(trait.Votes[value]).ToArray();
                double all = votes.Sum();
                TextBlock name = new TextBlock { Text = about.Values[value].Name, Margin = new Thickness(10, 0, 12, 0), MaxWidth = 150, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                Control bar = all > 0 ? new ShareBar(parties, votes) : new TextBlock { Text = "nobody voted", FontSize = 12, Opacity = 0.8, VerticalAlignment = VerticalAlignment.Center };
                AddRow(table, new Control?[] { name, bar, Number(OutcomeWords.Percent(all / outcome.Voted)) });
            }
        }

        content.Children.Add(table);
        content.Children.Add(new TextBlock { Text = "At the right: their part of all the votes. Point at a colour to read its party and share.", FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap });
    }

    // What moved the opinion since the election before.
    private void AddEvents(StackPanel content)
    {
        int from = before?.Cycle ?? -1;
        List<HistoryEvent> events = new List<HistoryEvent>(history.Events).FindAll(one => one.Cycle > from && one.Cycle <= outcome.Cycle);
        if (events.Count == 0)
        {
            return;
        }

        if (events.Count > MostEvents)
        {
            events.RemoveRange(0, events.Count - MostEvents);  // the last ones weigh the most
        }

        StackPanel list = new StackPanel { Spacing = 1, Margin = new Thickness(0, 2, 0, 0) };
        list.Children.Add(new TextBlock { Text = "What had happened", FontSize = 12, Opacity = 0.8 });
        foreach (HistoryEvent one in events)
        {
            TextBlock arrow = new TextBlock { Text = one.Helped ? "▲" : "▼", FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
            UiColours.Paint(arrow, TextBlock.ForegroundProperty, one.Helped ? UiColours.LikeBrush : UiColours.DislikeBrush);
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(arrow);
            line.Children.Add(new TextBlock { Text = NumberField.Write(one.Year) + ": " + one.Text, FontSize = 12 });
            list.Children.Add(line);
        }

        content.Children.Add(list);
    }
}
