// PartyResultsView.cs (subset 3.3 Interface)
//
// WHAT: the part "Results" of the Parties window: every election the party ran in,
// with its votes, its seats and whether it then governed. The history of its country
// is worked out beside the app, like in the Elections window, and kept until the
// country changes.

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The elections a party ran in (see the file header).</summary>
internal sealed class PartyResultsView
{
    private const double WidestBar = 80;  // for its best result: the other bars are measured against it
    private readonly EditingSession session;
    private readonly ContentControl content = new ContentControl();
    private Society? asked;
    private ElectionHistory? history;
    private CancellationTokenSource? running;
    private Party? shown;
    private string whyNone = "";  // what is said while there is no history

    /// <summary>Creates the part, empty.</summary>
    /// <param name="session">The open map's editing session.</param>
    public PartyResultsView(EditingSession session)
    {
        this.session = session;
    }

    /// <summary>The work under way, or the last one (tests wait for it).</summary>
    public Task Run { get; private set; } = Task.CompletedTask;

    /// <summary>What is shown (for tests).</summary>
    internal Control? Shown
    {
        get { return content.Content as Control; }
    }

    /// <summary>The results of a party.</summary>
    /// <param name="party">The party.</param>
    /// <param name="country">Its country.</param>
    /// <returns>The control; it fills itself when the history is ready.</returns>
    public Control Of(Party party, Society country)
    {
        shown = party;
        Society toRun = LinkedOffices.WithTheirSeats(country, session.Editor.Characters);
        if (!LinkedOffices.IsSame(toRun, asked))
        {
            asked = toRun;
            history = null;
            running?.Cancel();
            running = new CancellationTokenSource();
            Run = RunAsync(toRun, running.Token);
        }
        else
        {
            Show(whyNone);
        }

        // The same control is given again each time the details are made: it must first leave the old ones.
        (content.Parent as Panel)?.Children.Remove(content);
        return content;
    }

    /// <summary>Stops the work under way (the window closes).</summary>
    public void Stop()
    {
        running?.Cancel();
    }

    private async Task RunAsync(Society country, CancellationToken stop)
    {
        List<string> problems = SocietyCheck.Problems(country);
        if (problems.Count > 0)
        {
            Show("No results yet. " + problems[0]);
            return;
        }

        Show("Working out the elections...");
        try
        {
            ElectionHistory made = await Task.Run(() => ElectionRun.Of(country, stop), stop);
            if (!stop.IsCancellationRequested)
            {
                history = made;
                Show("");
            }
        }
        catch (OperationCanceledException)
        {
            // The country changed, or the window was closed: nothing to show.
        }
        catch (Exception failed) when (!stop.IsCancellationRequested)
        {
            Show("The simulation failed: " + failed.Message);  // without this, "Working out..." would stay for ever
        }
    }

    // The table, or a sentence while there is none.
    private void Show(string words)
    {
        whyNone = words;
        content.Content = history == null || shown == null ? new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap } : Table(history, shown);
    }

    private static StackPanel Table(ElectionHistory history, Party party)
    {
        List<(ElectionOutcome Outcome, PartyScore Score, string Name)> ran = new List<(ElectionOutcome, PartyScore, string)>();
        foreach (ElectionTrack track in history.Elections)
        {
            foreach (ElectionOutcome outcome in track.Outcomes)
            {
                if (outcome.ScoreOf(party.Id) is PartyScore score)
                {
                    ran.Add((outcome, score, history.Society.FindElection(track.ElectionId)!.Name));
                }
            }
        }

        ran.Sort((a, b) => a.Outcome.Year.CompareTo(b.Outcome.Year));
        StackPanel area = new StackPanel { Spacing = 6 };
        area.Children.Add(new TextBlock { Text = Summary(ran), TextWrapping = TextWrapping.Wrap });
        double best = 0.0001;  // never 0: the bars are divided by it
        ran.ForEach(one => best = Math.Max(best, one.Score.Share));
        Grid table = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Left };
        foreach ((ElectionOutcome outcome, PartyScore score, string name) in ran)
        {
            AddRow(table, party, (outcome, score, name), best);
        }

        area.Children.Add(table);
        return area;
    }

    // "It ran in 12 elections and governed after 4. Its best result: 34.1 % of the votes, in 1948."
    private static string Summary(List<(ElectionOutcome Outcome, PartyScore Score, string Name)> ran)
    {
        if (ran.Count == 0)
        {
            return "No election was held while it existed.";
        }

        (ElectionOutcome Outcome, PartyScore Score, string Name) best = ran[0];
        int governed = 0;
        foreach ((ElectionOutcome Outcome, PartyScore Score, string Name) one in ran)
        {
            best = one.Score.Share > best.Score.Share ? one : best;
            governed += Governs(one.Outcome, one.Score.PartyId) ? 1 : 0;
        }

        return "It ran in " + CountWords.Of(ran.Count, "election") + (governed == 0 ? " and never governed." : " and governed after " + governed + ".")
            + " Its best result: " + Percent(best.Score.Share) + " of the votes, in " + NumberField.Write(best.Outcome.Year) + ".";
    }

    private static bool Governs(ElectionOutcome outcome, string partyId)
    {
        return new List<string>(outcome.Government).Contains(partyId);
    }

    private static string Percent(double share)
    {
        return NumberField.Write(Math.Round(share * 1000) / 10) + " %";
    }

    private static void AddRow(Grid table, Party party, (ElectionOutcome Outcome, PartyScore Score, string Name) ran, double best)
    {
        (ElectionOutcome outcome, PartyScore score, string name) = ran;
        table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        StackPanel votes = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Width = WidestBar + 52 };
        votes.Children.Add(new Border { Width = Math.Max(1, WidestBar * score.Share / best), Height = 10, Background = ColourButton.BrushOf(party.Colour), VerticalAlignment = VerticalAlignment.Center });
        votes.Children.Add(new TextBlock { Text = Percent(score.Share), VerticalAlignment = VerticalAlignment.Center });
        Control[] cells =
        {
            new TextBlock { Text = NumberField.Write(outcome.Year) },
            new TextBlock { Text = name, MaxWidth = 100, TextTrimming = TextTrimming.CharacterEllipsis },
            votes,
            new TextBlock { Text = outcome.Seats == 1 ? (score.Seats == 1 ? "elected" : "") : score.Seats + " of " + outcome.Seats + " seats" },
            new TextBlock { Text = Governs(outcome, party.Id) && outcome.Seats > 1 ? "governs" : "", FontWeight = FontWeight.SemiBold },
        };
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i].Margin = new Thickness(0, 1, 9, 1);
            Grid.SetRow(cells[i], table.RowDefinitions.Count - 1);
            Grid.SetColumn(cells[i], i);
            table.Children.Add(cells[i]);
        }
    }
}
