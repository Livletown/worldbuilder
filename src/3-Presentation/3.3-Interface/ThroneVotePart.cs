// ThroneVotePart.cs (subset 3.3 Interface)
//
// WHAT: the boxes of a vote that gives a throne, in the event "Election" of "Generate
// people", when "The winner of a vote" takes the throne:
//   The vote             [Norland: President v] [Elections...]
//   ● Liberals   43.2 %  [The lawful heir v]
//   ● Greens     31.0 %  [A dynasty of the map v] [House Carrow]
// One line for each party of that country: who takes the throne if it wins.
// Once the vote is held (subset 1.22, ThroneVotes.cs), each line shows its share
// of the votes, the winner in bold.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.ThroneHistories;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A vote and who stands for each party (see the file header).</summary>
internal sealed class ThroneVotePart : StackPanel
{
    /// <summary>The width of the words before the boxes, as in the other lines of an event.</summary>
    public const double LabelWidth = 140;

    // One line: a party, who stands for it, and its result.
    private sealed record CampLine(Party Party, TakerChoice Choice, TextBlock Name, TextBlock Share);

    private readonly EditingSession session;
    private readonly Window window;
    private readonly Func<double> year;
    private readonly ComboBox electionBox = new ComboBox { Width = 180, PlaceholderText = "No country yet" };
    private readonly TextBlock ifItWins = new TextBlock { Text = "Who takes the throne if this party wins:", Opacity = 0.8 };
    private readonly StackPanel campLines = new StackPanel { Spacing = 4 };

    // What the user said, where it is not the usual answer; also for parties not shown: another year may bring them back.
    private readonly SortedDictionary<string, VoteCamp> said = new SortedDictionary<string, VoteCamp>(StringComparer.Ordinal);
    private List<CampLine> lines = new List<CampLine>();
    private ThroneVotes votes = ThroneVotes.None;
    private IReadOnlyList<(Society Country, OfficeElection Election)> offered = new List<(Society Country, OfficeElection Election)>();
    private ThroneVote? missing;  // the vote asked for, while its country is not in the simulator: it may come back (Ctrl+Z)
    private bool filling;

    /// <summary>Creates the boxes, empty.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="window">The window they are shown in.</param>
    /// <param name="year">Gives the year of the event.</param>
    public ThroneVotePart(EditingSession session, Window window, Func<double> year)
    {
        this.session = session;
        this.window = window;
        this.year = year;
        Spacing = 4;
        Button open = new Button { Content = "Elections..." };
        ToolTip.SetTip(open, "Opens the election simulator: its countries, their parties and who votes for them.");
        open.Click += (sender, e) => OpenElections();
        StackPanel first = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        first.Children.Add(new TextBlock { Text = "The vote", Width = LabelWidth, VerticalAlignment = VerticalAlignment.Center });
        first.Children.Add(electionBox);
        first.Children.Add(open);
        first.Children.Add(new InfoButton("The people of this country vote in the year of the event, under the law of this election, for one winner. "
            + "When the simulator holds this election in that very year, its own result is taken. With cycles longer than a year, the people are those of the cycle under way.\n\nFor each party, say who takes the throne if it wins."));
        Children.Add(first);
        Children.Add(ifItWins);
        Children.Add(campLines);
        electionBox.SelectionChanged += (sender, e) => OnElectionChosen();
    }

    /// <summary>Raised when a dynasty or a person was chosen in another window (the boxes tell of themselves).</summary>
    public event EventHandler? Changed;

    /// <summary>The vote as the boxes say, or null when none is chosen.</summary>
    public ThroneVote? Vote
    {
        get
        {
            if (electionBox.SelectedIndex < 0 || electionBox.SelectedIndex >= offered.Count)
            {
                return missing;
            }

            KeepWhatIsSaid();
            (Society country, OfficeElection election) = offered[electionBox.SelectedIndex];
            return new ThroneVote(country.Id, election.Id, new List<VoteCamp>(said.Values));
        }
    }

    /// <summary>Shows a vote.</summary>
    /// <param name="shown">The countries of the map.</param>
    /// <param name="vote">The vote, or null for none.</param>
    public void Fill(ThroneVotes shown, ThroneVote? vote)
    {
        votes = shown;
        offered = shown.All;
        filling = true;
        List<string> words = offered.Select(one => one.Country.Name + ": " + one.Election.Name).ToList();
        if (electionBox.ItemsSource is not List<string> before || !ObjectFilterPanel.SameTexts(before, words))
        {
            electionBox.ItemsSource = words;
        }

        electionBox.SelectedIndex = offered.ToList().FindIndex(one => one.Country.Id == vote?.SocietyId && one.Election.Id == vote?.ElectionId);
        filling = false;
        missing = electionBox.SelectedIndex < 0 ? vote : null;
        lines = new List<CampLine>();  // what they say is in the vote
        said.Clear();
        foreach (VoteCamp camp in vote?.Camps ?? new List<VoteCamp>())
        {
            said[camp.PartyId] = camp;
        }

        MakeLines(true);
    }

    /// <summary>Shows the parties of the year typed: some are founded or dissolved during the history.</summary>
    public void FollowYear()
    {
        MakeLines(false);
    }

    /// <summary>Writes the result beside each party.</summary>
    /// <param name="result">The result, or null to take the numbers away.</param>
    public void ShowResult(VoteResult? result)
    {
        foreach (CampLine line in lines)
        {
            bool won = result != null && result.WinnerId == line.Party.Id;
            PartyScore? score = result?.Outcome.ScoreOf(line.Party.Id);
            line.Share.Text = score == null ? "" : OutcomeWords.Percent(score.Share);
            line.Share.FontWeight = won ? FontWeight.Bold : FontWeight.Normal;
            line.Name.FontWeight = line.Share.FontWeight;
        }
    }

    /// <summary>The lines, one for each party (for tests): its ID, its boxes, its share as written.</summary>
    internal IReadOnlyList<(string PartyId, TakerChoice Choice, string Share)> Camps
    {
        get { return lines.ConvertAll(line => (line.Party.Id, line.Choice, line.Share.Text ?? "")); }
    }

    private void OnElectionChosen()
    {
        if (!filling)
        {
            KeepWhatIsSaid();
            missing = null;
            MakeLines(true);
        }
    }

    // A usual answer is not kept: it depends on the place of the party in the list, and two parties
    // must not stand for the same person because a third one was founded.
    private void KeepWhatIsSaid()
    {
        for (int place = 0; place < lines.Count; place++)
        {
            VoteCamp camp = CampOf(lines[place]);
            if (camp == VoteCamp.Usual(camp.PartyId, place))
            {
                said.Remove(camp.PartyId);
            }
            else
            {
                said[camp.PartyId] = camp;
            }
        }
    }

    private static VoteCamp CampOf(CampLine line)
    {
        return new VoteCamp(line.Party.Id, line.Choice.Taker)
        {
            DynastyId = line.Choice.DynastyId,
            PersonId = line.Choice.PersonId,
            NewDynastyName = line.Choice.NewDynastyName,
        };
    }

    // One line for each party of the year. "Again" makes them even when the parties are the same.
    private void MakeLines(bool again)
    {
        ThroneVote? vote = Vote;
        IReadOnlyList<Party> parties = votes.PartiesAt(vote, year());
        if (!again && parties.SequenceEqual(lines.Select(line => line.Party)))
        {
            return;
        }

        if (!again)
        {
            KeepWhatIsSaid();
        }

        lines = new List<CampLine>();
        campLines.Children.Clear();
        ifItWins.IsVisible = parties.Count > 0;
        for (int place = 0; place < parties.Count; place++)
        {
            VoteCamp camp = said.GetValueOrDefault(parties[place].Id) ?? VoteCamp.Usual(parties[place].Id, place);
            TakerChoice choice = new TakerChoice(session, window, year);
            choice.Offer(ThroneVote.TakersOfCamps, new ThroneEvent(ThroneEventKind.Election, 0)
            {
                Taker = camp.Taker, TakerDynastyId = camp.DynastyId, TakerPersonId = camp.PersonId, NewDynastyName = camp.NewDynastyName,
            });
            choice.Changed += (sender, e) => Changed?.Invoke(this, EventArgs.Empty);
            AddLine(parties[place], choice);
        }
    }

    private void AddLine(Party party, TakerChoice choice)
    {
        TextBlock name = new TextBlock { Text = party.NameInShort, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(name, party.BothNames);
        TextBlock share = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 0, 0) };
        Ellipse dot = new Ellipse
        {
            Width = 10, Height = 10, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center,
            Fill = new SolidColorBrush(Color.FromRgb(party.Colour.Red, party.Colour.Green, party.Colour.Blue)),
        };
        DockPanel words = new DockPanel { Width = LabelWidth };
        DockPanel.SetDock(dot, Dock.Left);
        DockPanel.SetDock(share, Dock.Right);
        words.Children.AddRange(new Control[] { dot, share, name });
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(words);
        line.Children.Add(choice);
        campLines.Children.Add(line);
        lines.Add(new CampLine(party, choice, name, share));
    }

    private void OpenElections()
    {
        ElectionsWindow opened = ElectionsWindow.Open(ToolWindows.MainOf(window), session, message => { });
        string? country = Vote?.SocietyId;
        if (country != null && opened.Desk.Society?.Id != country)
        {
            opened.Desk.Open(country);
        }
    }
}
